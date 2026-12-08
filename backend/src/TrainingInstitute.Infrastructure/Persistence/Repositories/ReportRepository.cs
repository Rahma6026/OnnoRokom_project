using Microsoft.EntityFrameworkCore;
using TrainingInstitute.Application.Abstractions;
using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Domain.Exceptions;

namespace TrainingInstitute.Infrastructure.Persistence.Repositories;

public sealed class ReportRepository(AppDbContext db) : IReportRepository
{
    public async Task<DailyCollectionReportDto> GetDailyCollectionReportAsync(
        long branchId,
        DateOnly dhakaDate,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        CancellationToken ct = default)
    {
        var branch = await db.Branches
            .AsNoTracking()
            .Where(b => b.Id == branchId)
            .Select(b => new { b.Id, b.Name, b.Code })
            .FirstOrDefaultAsync(ct);

        if (branch is null)
        {
            throw new NotFoundException($"Branch with ID {branchId} was not found.");
        }

        var payments = await db.Payments
            .AsNoTracking()
            .Where(p => p.BranchId == branchId && p.ReceivedAt >= startUtc && p.ReceivedAt < endUtc)
            .OrderByDescending(p => p.ReceivedAt)
            .ThenByDescending(p => p.Id)
            .Select(p => new CollectionPaymentRowDto(
                p.Id,
                p.Admission.StudentId,
                p.Admission.Student.Name,
                p.Admission.Student.Mobile,
                p.ReceiptNumber,
                p.Amount,
                p.Note,
                p.ReceivedAt,
                p.Reversal != null))
            .ToListAsync(ct);

        var reversals = await db.PaymentReversals
            .AsNoTracking()
            .Where(r => r.OriginalBranchId == branchId && r.ReversedAt >= startUtc && r.ReversedAt < endUtc)
            .OrderByDescending(r => r.ReversedAt)
            .ThenByDescending(r => r.Id)
            .Select(r => new CollectionReversalRowDto(
                r.Id,
                r.PaymentId,
                r.Payment.Admission.StudentId,
                r.Payment.Admission.Student.Name,
                r.Payment.ReceiptNumber,
                r.Payment.Amount,
                r.Reason,
                r.ReversedAt))
            .ToListAsync(ct);

        long totalCollected = payments.Sum(p => p.Amount);
        long totalReversed = reversals.Sum(r => r.Amount);
        long netCollection = totalCollected - totalReversed;

        return new DailyCollectionReportDto(
            branch.Id,
            branch.Name,
            branch.Code,
            dhakaDate.ToString("yyyy-MM-dd"),
            totalCollected,
            payments.Count,
            totalReversed,
            reversals.Count,
            netCollection,
            payments,
            reversals);
    }

    public async Task<BranchDueReportDto> GetBranchDueReportAsync(
        long branchId,
        long? programId,
        CancellationToken ct = default)
    {
        var branch = await db.Branches
            .AsNoTracking()
            .Where(b => b.Id == branchId)
            .Select(b => new { b.Id, b.Name, b.Code })
            .FirstOrDefaultAsync(ct);

        if (branch is null)
        {
            throw new NotFoundException($"Branch with ID {branchId} was not found.");
        }

        var query = db.Admissions
            .AsNoTracking()
            .Where(a => a.BranchId == branchId);

        if (programId.HasValue && programId.Value > 0)
        {
            query = query.Where(a => a.ProgramId == programId.Value);
        }

        var rows = await query
            .Select(a => new
            {
                a.ProgramId,
                ProgramName = a.Program.Name,
                a.StudentId,
                StudentName = a.Student.Name,
                a.Student.Mobile,
                a.TotalPayable,
                TotalReceived = a.Payments.Sum(p => (long?)p.Amount) ?? 0L,
                TotalReversed = a.Payments.Where(p => p.Reversal != null).Sum(p => (long?)p.Amount) ?? 0L
            })
            .ToListAsync(ct);

        var withDue = rows
            .Select(r =>
            {
                long netPaid = r.TotalReceived - r.TotalReversed;
                long due = r.TotalPayable - netPaid;
                return new
                {
                    r.ProgramId,
                    r.ProgramName,
                    r.StudentId,
                    r.StudentName,
                    r.Mobile,
                    r.TotalPayable,
                    r.TotalReceived,
                    r.TotalReversed,
                    Due = due
                };
            })
            .Where(r => r.Due > 0)
            .ToList();

        var programGroups = withDue
            .GroupBy(r => new { r.ProgramId, r.ProgramName })
            .OrderBy(g => g.Key.ProgramName)
            .Select(g =>
            {
                var students = g
                    .OrderByDescending(s => s.Due)
                    .ThenBy(s => s.StudentName)
                    .Select(s => new StudentDueRowDto(
                        s.StudentId,
                        s.StudentName,
                        s.Mobile,
                        s.TotalPayable,
                        s.TotalReceived,
                        s.TotalReversed,
                        s.Due))
                    .ToList();

                return new ProgramDueGroupDto(
                    g.Key.ProgramId,
                    g.Key.ProgramName,
                    students.Count,
                    students.Sum(s => s.TotalPayable),
                    students.Sum(s => s.TotalReceived),
                    students.Sum(s => s.TotalReversed),
                    students.Sum(s => s.Due),
                    students);
            })
            .ToList();

        return new BranchDueReportDto(
            branch.Id,
            branch.Name,
            branch.Code,
            programGroups.Sum(p => p.TotalDue),
            withDue.Count,
            programGroups);
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(
        long branchId,
        DateOnly dhakaDate,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        CancellationToken ct = default)
    {
        var branch = await db.Branches
            .AsNoTracking()
            .Where(b => b.Id == branchId)
            .Select(b => new { b.Id, b.Name, b.Code })
            .FirstOrDefaultAsync(ct);

        if (branch is null)
        {
            throw new NotFoundException($"Branch with ID {branchId} was not found.");
        }

        var admissionFinancials = await db.Admissions
            .AsNoTracking()
            .Where(a => a.BranchId == branchId)
            .Select(a => new
            {
                a.TotalPayable,
                NetPaid = a.Payments
                    .Where(p => p.Reversal == null)
                    .Sum(p => (long?)p.Amount) ?? 0L
            })
            .ToListAsync(ct);

        int totalStudents = admissionFinancials.Count;
        long totalOutstandingDues = admissionFinancials.Sum(a => a.TotalPayable - a.NetPaid);

        var todayPayments = await db.Payments
            .AsNoTracking()
            .Where(p => p.BranchId == branchId && p.ReceivedAt >= startUtc && p.ReceivedAt < endUtc)
            .Select(p => p.Amount)
            .ToListAsync(ct);

        var todayReversals = await db.PaymentReversals
            .AsNoTracking()
            .Where(r => r.OriginalBranchId == branchId && r.ReversedAt >= startUtc && r.ReversedAt < endUtc)
            .Select(r => r.Payment.Amount)
            .ToListAsync(ct);

        long todaysCollection = todayPayments.Sum();
        long todaysReversalAmount = todayReversals.Sum();

        return new DashboardSummaryDto(
            branch.Id,
            branch.Name,
            branch.Code,
            dhakaDate.ToString("yyyy-MM-dd"),
            totalStudents,
            totalOutstandingDues,
            todaysCollection,
            todayPayments.Count,
            todaysReversalAmount,
            todayReversals.Count,
            todaysCollection - todaysReversalAmount);
    }
}
