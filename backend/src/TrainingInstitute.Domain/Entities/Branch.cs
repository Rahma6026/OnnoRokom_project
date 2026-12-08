namespace TrainingInstitute.Domain.Entities;

public sealed class Branch
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty; // 3-digit zero-padded string, e.g. "001"
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public BranchReceiptSequence? ReceiptSequence { get; set; }
}

public sealed class BranchReceiptSequence
{
    public long BranchId { get; set; }
    public long LastSequence { get; set; }

    public Branch Branch { get; set; } = null!;
}
