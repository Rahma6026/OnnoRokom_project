namespace TrainingInstitute.Domain.Entities;

public sealed class Payment
{
    public long Id { get; set; }
    public long AdmissionId { get; set; }
    public long BranchId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }

    public Admission Admission { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public PaymentReversal? Reversal { get; set; }
}

public sealed class PaymentReversal
{
    public long Id { get; set; }
    public long PaymentId { get; set; }
    public long OriginalBranchId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset ReversedAt { get; set; }

    public Payment Payment { get; set; } = null!;
    public Branch OriginalBranch { get; set; } = null!;
}

public sealed class IdempotencyRecord
{
    public long Id { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public long ResourceId { get; set; }
    public string RequestHash { get; set; } = string.Empty;
    public int ResponseStatusCode { get; set; }
    public string ResponseBody { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
