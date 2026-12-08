namespace TrainingInstitute.Application.DTOs;

public sealed record CreatePaymentRequest(
    long BranchId,
    long Amount,
    string? Note,
    DateTimeOffset? ReceivedAt = null);

public sealed record PaymentReceiptDto(
    long PaymentId,
    long StudentId,
    string StudentName,
    string StudentMobile,
    long AdmissionId,
    long BranchId,
    string BranchCode,
    string BranchName,
    string ProgramName,
    string ReceiptNumber,
    long Amount,
    string? Note,
    DateTimeOffset ReceivedAt,
    long TotalPayable,
    long TotalPaidAfterPayment,
    long RemainingDue);

public sealed record ReversePaymentRequest(string Reason);

public sealed record PaymentReversalResponseDto(
    long ReversalId,
    long PaymentId,
    long StudentId,
    string OriginalReceiptNumber,
    long OriginalBranchId,
    string OriginalBranchName,
    long Amount,
    string Reason,
    DateTimeOffset ReversedAt,
    long UpdatedOutstandingDue);

public sealed record CollectionPaymentRowDto(
    long PaymentId,
    long StudentId,
    string StudentName,
    string StudentMobile,
    string ReceiptNumber,
    long Amount,
    string? Note,
    DateTimeOffset ReceivedAt,
    bool IsReversed);

public sealed record CollectionReversalRowDto(
    long ReversalId,
    long PaymentId,
    long StudentId,
    string StudentName,
    string OriginalReceiptNumber,
    long Amount,
    string Reason,
    DateTimeOffset ReversedAt);

public sealed record DailyCollectionReportDto(
    long BranchId,
    string BranchName,
    string BranchCode,
    string Date,
    long TotalCollected,
    int PaymentCount,
    long TotalReversed,
    int ReversalCount,
    long NetCollection,
    IReadOnlyList<CollectionPaymentRowDto> Payments,
    IReadOnlyList<CollectionReversalRowDto> Reversals);

public sealed record StudentDueRowDto(
    long StudentId,
    string StudentName,
    string Mobile,
    long TotalPayable,
    long TotalReceived,
    long TotalReversed,
    long Due);

public sealed record ProgramDueGroupDto(
    long ProgramId,
    string ProgramName,
    int StudentCount,
    long TotalPayable,
    long TotalReceived,
    long TotalReversed,
    long TotalDue,
    IReadOnlyList<StudentDueRowDto> Students);

public sealed record BranchDueReportDto(
    long BranchId,
    string BranchName,
    string BranchCode,
    long TotalDue,
    int TotalStudentsWithDue,
    IReadOnlyList<ProgramDueGroupDto> Programs);

public sealed record DashboardSummaryDto(
    long BranchId,
    string BranchName,
    string BranchCode,
    string Date,
    int TotalStudents,
    long TotalOutstandingDues,
    long TodaysCollection,
    int TodaysPaymentCount,
    long TodaysReversalAmount,
    int TodaysReversalCount,
    long TodaysNetCollection);
