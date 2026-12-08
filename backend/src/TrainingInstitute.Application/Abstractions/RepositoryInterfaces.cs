using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Domain.Services;

namespace TrainingInstitute.Application.Abstractions;

public interface IBranchRepository
{
    Task<IReadOnlyList<BranchDto>> GetAllAsync(CancellationToken ct = default);
    Task<BranchDto?> GetByIdAsync(long branchId, CancellationToken ct = default);
    Task<bool> ExistsByNameAsync(string name, CancellationToken ct = default);
    Task<BranchDto> CreateWithSequenceAsync(string name, string? address, DateTimeOffset createdAt, CancellationToken ct = default);
}

public interface IProgramRepository
{
    Task<IReadOnlyList<ProgramDto>> GetAllWithCoursesAsync(CancellationToken ct = default);
    Task<ProgramDto?> GetByIdWithCoursesAsync(long programId, CancellationToken ct = default);
    Task<bool> ExistsByNameAsync(string name, CancellationToken ct = default);
    Task<ProgramDto> CreateProgramWithCoursesAsync(
        string name,
        string? description,
        IReadOnlyList<CourseInputItem> courses,
        DateTimeOffset now,
        CancellationToken ct = default);
    Task<ProgramDto> AddCoursesAsync(
        long programId,
        IReadOnlyList<CourseInputItem> courses,
        DateTimeOffset now,
        CancellationToken ct = default);
    Task<CourseDto> UpdateCourseFeeAsync(
        long courseId,
        long newFee,
        DateTimeOffset now,
        CancellationToken ct = default);
}

public interface IStudentRepository
{
    Task<IReadOnlyList<CourseFeeInput>> GetProgramCoursesForAdmissionAsync(
        long programId,
        IReadOnlyList<long> courseIds,
        CancellationToken ct = default);

    Task<StudentDetailDto> CreateAdmissionAsync(
        string name,
        string mobile,
        long branchId,
        long programId,
        AdmissionCalculationResult calculation,
        DateTimeOffset admittedAt,
        CancellationToken ct = default);

    Task<PagedResult<StudentListItemDto>> SearchPagedAsync(
        string? search,
        long? branchId,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<StudentDetailDto?> GetDetailsByIdAsync(long studentId, CancellationToken ct = default);
}

public sealed record IdempotentCommandResult<T>(int StatusCode, T Body, bool WasReplayed);

public interface IPaymentRepository
{
    Task<IdempotentCommandResult<PaymentReceiptDto>> ExecutePaymentAsync(
        long studentId,
        long branchId,
        long amount,
        string? note,
        DateTimeOffset receivedAt,
        string? idempotencyKey,
        string requestHash,
        CancellationToken ct = default);

    Task<IdempotentCommandResult<PaymentReversalResponseDto>> ExecuteReversalAsync(
        long paymentId,
        string reason,
        DateTimeOffset reversedAt,
        string? idempotencyKey,
        string requestHash,
        CancellationToken ct = default);
}

public interface IReportRepository
{
    Task<DailyCollectionReportDto> GetDailyCollectionReportAsync(
        long branchId,
        DateOnly dhakaDate,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        CancellationToken ct = default);

    Task<BranchDueReportDto> GetBranchDueReportAsync(
        long branchId,
        long? programId,
        CancellationToken ct = default);

    Task<DashboardSummaryDto> GetDashboardSummaryAsync(
        long branchId,
        DateOnly dhakaDate,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        CancellationToken ct = default);
}
