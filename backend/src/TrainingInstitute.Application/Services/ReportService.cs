using System.Globalization;
using TrainingInstitute.Application.Abstractions;
using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Domain.Exceptions;

namespace TrainingInstitute.Application.Services;

public sealed class ReportService(
    IReportRepository reportRepository,
    IBangladeshClock clock)
{
    public Task<DailyCollectionReportDto> GetDailyCollectionReportAsync(
        long branchId,
        string? dateString,
        CancellationToken ct = default)
    {
        DateOnly dhakaDate = ParseOrTodayDhakaDate(dateString);
        var (startUtc, endUtc) = clock.GetDhakaDayUtcRange(dhakaDate);
        return reportRepository.GetDailyCollectionReportAsync(branchId, dhakaDate, startUtc, endUtc, ct);
    }

    public Task<BranchDueReportDto> GetBranchDueReportAsync(
        long branchId,
        long? programId,
        CancellationToken ct = default)
    {
        return reportRepository.GetBranchDueReportAsync(branchId, programId, ct);
    }

    public Task<DashboardSummaryDto> GetDashboardSummaryAsync(
        long branchId,
        string? dateString,
        CancellationToken ct = default)
    {
        DateOnly dhakaDate = ParseOrTodayDhakaDate(dateString);
        var (startUtc, endUtc) = clock.GetDhakaDayUtcRange(dhakaDate);
        return reportRepository.GetDashboardSummaryAsync(branchId, dhakaDate, startUtc, endUtc, ct);
    }

    private DateOnly ParseOrTodayDhakaDate(string? dateString)
    {
        if (string.IsNullOrWhiteSpace(dateString))
        {
            return clock.TodayDhaka;
        }

        if (!DateOnly.TryParseExact(dateString.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            throw new DomainValidationException("Date must be in YYYY-MM-DD format.");
        }

        return parsed;
    }
}
