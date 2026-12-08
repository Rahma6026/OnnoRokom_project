using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TrainingInstitute.Application.Abstractions;
using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Domain.Exceptions;

namespace TrainingInstitute.Application.Services;

public sealed class PaymentService(
    IPaymentRepository paymentRepository,
    IBangladeshClock clock,
    ILogger<PaymentService> logger)
{
    public async Task<IdempotentCommandResult<PaymentReceiptDto>> CollectPaymentAsync(
        long studentId,
        CreatePaymentRequest request,
        string? idempotencyKey,
        CancellationToken ct = default)
    {
        DateTimeOffset now = clock.UtcNow;
        DateTimeOffset receivedAt = request.ReceivedAt?.ToUniversalTime() ?? now;

        // Allow up to 2 seconds of clock skew only if explicitly needed? No — requirement 5.7 states:
        // "receivedAt must never be in the future."
        if (receivedAt > now)
        {
            throw new DomainValidationException("Payment receivedAt timestamp cannot be in the future.");
        }

        string? normalizedNote = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        string? normalizedKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();
        string requestHash = ComputeRequestHash(new
        {
            studentId,
            request.BranchId,
            request.Amount,
            Note = normalizedNote
        });

        var result = await paymentRepository.ExecutePaymentAsync(
            studentId,
            request.BranchId,
            request.Amount,
            normalizedNote,
            receivedAt,
            normalizedKey,
            requestHash,
            ct);

        logger.LogInformation(
            "Payment {PaymentId} processed for student {StudentId} at branch {BranchId}. Receipt={ReceiptNumber}, Amount={Amount}, Replayed={Replayed}",
            result.Body.PaymentId, studentId, request.BranchId, result.Body.ReceiptNumber, result.Body.Amount, result.WasReplayed);

        return result;
    }

    public async Task<IdempotentCommandResult<PaymentReversalResponseDto>> ReversePaymentAsync(
        long paymentId,
        ReversePaymentRequest request,
        string? idempotencyKey,
        CancellationToken ct = default)
    {
        string trimmedReason = request.Reason.Trim();
        string? normalizedKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();
        string requestHash = ComputeRequestHash(new
        {
            paymentId,
            Reason = trimmedReason
        });

        var result = await paymentRepository.ExecuteReversalAsync(
            paymentId,
            trimmedReason,
            clock.UtcNow,
            normalizedKey,
            requestHash,
            ct);

        logger.LogInformation(
            "Reversal {ReversalId} processed for payment {PaymentId} (Receipt={ReceiptNumber}). OriginalBranch={BranchId}, Amount={Amount}, Replayed={Replayed}",
            result.Body.ReversalId, paymentId, result.Body.OriginalReceiptNumber, result.Body.OriginalBranchId, result.Body.Amount, result.WasReplayed);

        return result;
    }

    private static string ComputeRequestHash(object payload)
    {
        string json = JsonSerializer.Serialize(payload);
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        return Convert.ToHexString(bytes);
    }
}
