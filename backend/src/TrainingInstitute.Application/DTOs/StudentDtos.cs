namespace TrainingInstitute.Application.DTOs;

public sealed record CreateStudentAdmissionRequest(
    string Name,
    string Mobile,
    long BranchId,
    long ProgramId,
    IReadOnlyList<long> CourseIds,
    decimal DiscountPercentage);

public sealed record StudentListItemDto(
    long StudentId,
    long AdmissionId,
    string Name,
    string Mobile,
    long BranchId,
    string BranchName,
    long ProgramId,
    string ProgramName,
    long TotalPayable,
    long TotalPaid,
    long Due,
    DateTimeOffset AdmittedAt);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record AdmissionCourseDetailDto(
    long CourseId,
    string CourseName,
    long OriginalFee,
    long AllocatedDiscount,
    long NetPayable);

public sealed record PaymentItemDto(
    long Id,
    long BranchId,
    string BranchName,
    string ReceiptNumber,
    long Amount,
    string? Note,
    DateTimeOffset ReceivedAt,
    bool IsReversed,
    ReversalItemDto? Reversal);

public sealed record ReversalItemDto(
    long Id,
    long PaymentId,
    string OriginalReceiptNumber,
    long OriginalBranchId,
    string OriginalBranchName,
    long Amount,
    string Reason,
    DateTimeOffset ReversedAt);

public sealed record StudentDetailDto(
    long StudentId,
    long AdmissionId,
    string Name,
    string Mobile,
    long BranchId,
    string BranchName,
    long ProgramId,
    string ProgramName,
    DateTimeOffset AdmittedAt,
    long TotalCourseFee,
    decimal DiscountPercentage,
    long DiscountAmount,
    long TotalPayable,
    long TotalReceived,
    long TotalReversed,
    long NetPaid,
    long OutstandingDue,
    IReadOnlyList<AdmissionCourseDetailDto> Courses,
    IReadOnlyList<PaymentItemDto> Payments,
    IReadOnlyList<ReversalItemDto> Reversals);
