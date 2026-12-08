using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using TrainingInstitute.Application.Abstractions;
using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Domain.Entities;
using TrainingInstitute.Domain.Exceptions;
using TrainingInstitute.Domain.Services;

namespace TrainingInstitute.Infrastructure.Persistence.Repositories;

public sealed class PaymentRepository(AppDbContext db) : IPaymentRepository
{
    private const string CreatePaymentOp = "CREATE_PAYMENT";
    private const string ReversePaymentOp = "REVERSE_PAYMENT";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<IdempotentCommandResult<PaymentReceiptDto>> ExecutePaymentAsync(
        long studentId,
        long branchId,
        long amount,
        string? note,
        DateTimeOffset receivedAt,
        string? idempotencyKey,
        string requestHash,
        CancellationToken ct = default)
    {
        if (amount <= 0)
        {
            throw new DomainValidationException("Payment amount must be a positive integer.");
        }

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            var conn = (NpgsqlConnection)db.Database.GetDbConnection();
            var npgsqlTx = (NpgsqlTransaction)tx.GetDbTransaction();

            // 1. Lock the student's admission row FIRST to serialize all concurrent payments/reversals for this student.
            long admissionId;
            long totalPayable;
            string studentName;
            string studentMobile;
            string programName;

            await using (var lockCmd = new NpgsqlCommand(@"
                SELECT a.id, a.total_payable, s.name, s.mobile, pr.name
                FROM admissions a
                INNER JOIN students s ON s.id = a.student_id
                INNER JOIN programs pr ON pr.id = a.program_id
                WHERE a.student_id = @studentId
                FOR UPDATE OF a", conn, npgsqlTx))
            {
                lockCmd.Parameters.AddWithValue("studentId", studentId);
                await using var reader = await lockCmd.ExecuteReaderAsync(ct);
                if (!await reader.ReadAsync(ct))
                {
                    throw new NotFoundException($"Student with ID {studentId} was not found.");
                }

                admissionId = reader.GetInt64(0);
                totalPayable = reader.GetInt64(1);
                studentName = reader.GetString(2);
                studentMobile = reader.GetString(3);
                programName = reader.GetString(4);
            }

            // 2. Check idempotency inside the locked transaction so duplicate clicks return the original receipt.
            if (!string.IsNullOrEmpty(idempotencyKey))
            {
                var existing = await db.IdempotencyRecords
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r =>
                        r.IdempotencyKey == idempotencyKey &&
                        r.Operation == CreatePaymentOp &&
                        r.ResourceId == studentId, ct);

                if (existing is not null)
                {
                    if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
                    {
                        throw new ConflictException("The provided Idempotency-Key was already used with a different payment payload.");
                    }

                    var replayed = JsonSerializer.Deserialize<PaymentReceiptDto>(existing.ResponseBody, JsonOptions)!;
                    await tx.CommitAsync(ct);
                    return new IdempotentCommandResult<PaymentReceiptDto>(existing.ResponseStatusCode, replayed, true);
                }
            }

            // 3. Validate receiving branch exists before sequence allocation.
            string branchCode;
            string branchName;
            await using (var branchCmd = new NpgsqlCommand(
                "SELECT code, name FROM branches WHERE id = @branchId", conn, npgsqlTx))
            {
                branchCmd.Parameters.AddWithValue("branchId", branchId);
                await using var reader = await branchCmd.ExecuteReaderAsync(ct);
                if (!await reader.ReadAsync(ct))
                {
                    throw new NotFoundException($"Branch with ID {branchId} was not found.");
                }

                branchCode = reader.GetString(0);
                branchName = reader.GetString(1);
            }

            // 4. Compute exact live net paid directly from PostgreSQL ledger inside the locked transaction.
            long netPaid;
            await using (var sumCmd = new NpgsqlCommand(@"
                SELECT COALESCE(SUM(p.amount), 0)::bigint
                FROM payments p
                LEFT JOIN payment_reversals r ON r.payment_id = p.id
                WHERE p.admission_id = @admissionId AND r.id IS NULL", conn, npgsqlTx))
            {
                sumCmd.Parameters.AddWithValue("admissionId", admissionId);
                netPaid = Convert.ToInt64(await sumCmd.ExecuteScalarAsync(ct));
            }

            long currentDue = totalPayable - netPaid;
            if (amount > currentDue)
            {
                // Rollback happens naturally without ever touching branch_receipt_sequences (zero gaps!).
                throw new UnprocessableEntityException(
                    $"Payment amount of {amount:N0} BDT exceeds the outstanding due of {currentDue:N0} BDT.");
            }

            // 5. All validations succeeded -> atomically increment branch receipt sequence inside the same transaction.
            long nextSeq;
            await using (var seqCmd = new NpgsqlCommand(@"
                UPDATE branch_receipt_sequences
                SET last_sequence = last_sequence + 1
                WHERE branch_id = @branchId
                RETURNING last_sequence", conn, npgsqlTx))
            {
                seqCmd.Parameters.AddWithValue("branchId", branchId);
                object? seqObj = await seqCmd.ExecuteScalarAsync(ct);
                if (seqObj is null)
                {
                    throw new NotFoundException($"Receipt sequence for branch {branchId} was not found.");
                }

                nextSeq = Convert.ToInt64(seqObj);
            }

            string receiptNumber = FinancialCalculator.FormatReceiptNumber(branchCode, nextSeq);

            var payment = new Payment
            {
                AdmissionId = admissionId,
                BranchId = branchId,
                ReceiptNumber = receiptNumber,
                Amount = amount,
                Note = note,
                ReceivedAt = receivedAt
            };
            db.Payments.Add(payment);
            await db.SaveChangesAsync(ct);

            long totalPaidAfter = netPaid + amount;
            long remainingDue = totalPayable - totalPaidAfter;

            var dto = new PaymentReceiptDto(
                payment.Id,
                studentId,
                studentName,
                studentMobile,
                admissionId,
                branchId,
                branchCode,
                branchName,
                programName,
                receiptNumber,
                amount,
                note,
                receivedAt,
                totalPayable,
                totalPaidAfter,
                remainingDue);

            if (!string.IsNullOrEmpty(idempotencyKey))
            {
                db.IdempotencyRecords.Add(new IdempotencyRecord
                {
                    IdempotencyKey = idempotencyKey,
                    Operation = CreatePaymentOp,
                    ResourceId = studentId,
                    RequestHash = requestHash,
                    ResponseStatusCode = 201,
                    ResponseBody = JsonSerializer.Serialize(dto, JsonOptions),
                    CreatedAt = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync(ct);
            }

            await tx.CommitAsync(ct);
            return new IdempotentCommandResult<PaymentReceiptDto>(201, dto, false);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await tx.RollbackAsync(ct);
            throw new ConflictException("Conflicting concurrent payment request detected. Please retry.");
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<IdempotentCommandResult<PaymentReversalResponseDto>> ExecuteReversalAsync(
        long paymentId,
        string reason,
        DateTimeOffset reversedAt,
        string? idempotencyKey,
        string requestHash,
        CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            var conn = (NpgsqlConnection)db.Database.GetDbConnection();
            var npgsqlTx = (NpgsqlTransaction)tx.GetDbTransaction();

            // 1. Lookup admission_id first so we always acquire locks in fixed order: admissions -> payments.
            long? admissionIdLookup;
            await using (var findCmd = new NpgsqlCommand(
                "SELECT admission_id FROM payments WHERE id = @paymentId", conn, npgsqlTx))
            {
                findCmd.Parameters.AddWithValue("paymentId", paymentId);
                object? obj = await findCmd.ExecuteScalarAsync(ct);
                admissionIdLookup = obj is null ? null : Convert.ToInt64(obj);
            }

            if (admissionIdLookup is null)
            {
                throw new NotFoundException($"Payment with ID {paymentId} was not found.");
            }

            // Lock parent admission row first (consistent lock hierarchy with ExecutePaymentAsync).
            long totalPayable;
            long studentId;
            await using (var lockAdmCmd = new NpgsqlCommand(
                "SELECT student_id, total_payable FROM admissions WHERE id = @admissionId FOR UPDATE",
                conn, npgsqlTx))
            {
                lockAdmCmd.Parameters.AddWithValue("admissionId", admissionIdLookup.Value);
                await using var reader = await lockAdmCmd.ExecuteReaderAsync(ct);
                if (!await reader.ReadAsync(ct))
                {
                    throw new NotFoundException($"Admission for payment {paymentId} was not found.");
                }
                studentId = reader.GetInt64(0);
                totalPayable = reader.GetInt64(1);
            }

            // Lock the payment row itself.
            long originalBranchId;
            string originalBranchName;
            string receiptNumber;
            long amount;
            await using (var lockPayCmd = new NpgsqlCommand(@"
                SELECT p.branch_id, b.name, p.receipt_number, p.amount
                FROM payments p
                INNER JOIN branches b ON b.id = p.branch_id
                WHERE p.id = @paymentId
                FOR UPDATE OF p", conn, npgsqlTx))
            {
                lockPayCmd.Parameters.AddWithValue("paymentId", paymentId);
                await using var reader = await lockPayCmd.ExecuteReaderAsync(ct);
                if (!await reader.ReadAsync(ct))
                {
                    throw new NotFoundException($"Payment with ID {paymentId} was not found.");
                }
                originalBranchId = reader.GetInt64(0);
                originalBranchName = reader.GetString(1);
                receiptNumber = reader.GetString(2);
                amount = reader.GetInt64(3);
            }

            // 2. Check idempotency inside the locked transaction.
            if (!string.IsNullOrEmpty(idempotencyKey))
            {
                var existing = await db.IdempotencyRecords
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r =>
                        r.IdempotencyKey == idempotencyKey &&
                        r.Operation == ReversePaymentOp &&
                        r.ResourceId == paymentId, ct);

                if (existing is not null)
                {
                    if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
                    {
                        throw new ConflictException("The provided Idempotency-Key was already used with a different reversal payload.");
                    }

                    var replayed = JsonSerializer.Deserialize<PaymentReversalResponseDto>(existing.ResponseBody, JsonOptions)!;
                    await tx.CommitAsync(ct);
                    return new IdempotentCommandResult<PaymentReversalResponseDto>(existing.ResponseStatusCode, replayed, true);
                }
            }

            // 3. Enforce single-reversal rule (HTTP 409 if already reversed).
            bool alreadyReversed = await db.PaymentReversals.AnyAsync(r => r.PaymentId == paymentId, ct);
            if (alreadyReversed)
            {
                throw new ConflictException($"Payment {receiptNumber} has already been reversed.");
            }

            var reversal = new PaymentReversal
            {
                PaymentId = paymentId,
                OriginalBranchId = originalBranchId,
                Reason = reason,
                ReversedAt = reversedAt
            };
            db.PaymentReversals.Add(reversal);
            await db.SaveChangesAsync(ct);

            // 4. Recompute restored outstanding due.
            long netPaid;
            await using (var sumCmd = new NpgsqlCommand(@"
                SELECT COALESCE(SUM(p.amount), 0)::bigint
                FROM payments p
                LEFT JOIN payment_reversals r ON r.payment_id = p.id
                WHERE p.admission_id = @admissionId AND r.id IS NULL", conn, npgsqlTx))
            {
                sumCmd.Parameters.AddWithValue("admissionId", admissionIdLookup.Value);
                netPaid = Convert.ToInt64(await sumCmd.ExecuteScalarAsync(ct));
            }

            long updatedDue = totalPayable - netPaid;

            var dto = new PaymentReversalResponseDto(
                reversal.Id,
                paymentId,
                studentId,
                receiptNumber,
                originalBranchId,
                originalBranchName,
                amount,
                reason,
                reversedAt,
                updatedDue);

            if (!string.IsNullOrEmpty(idempotencyKey))
            {
                db.IdempotencyRecords.Add(new IdempotencyRecord
                {
                    IdempotencyKey = idempotencyKey,
                    Operation = ReversePaymentOp,
                    ResourceId = paymentId,
                    RequestHash = requestHash,
                    ResponseStatusCode = 201,
                    ResponseBody = JsonSerializer.Serialize(dto, JsonOptions),
                    CreatedAt = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync(ct);
            }

            await tx.CommitAsync(ct);
            return new IdempotentCommandResult<PaymentReversalResponseDto>(201, dto, false);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await tx.RollbackAsync(ct);
            throw new ConflictException("This payment has already been reversed.");
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }
}
