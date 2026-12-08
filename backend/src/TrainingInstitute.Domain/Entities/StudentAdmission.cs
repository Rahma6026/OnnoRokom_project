namespace TrainingInstitute.Domain.Entities;

public sealed class Student
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }

    public Admission? Admission { get; set; }
}

public sealed class Admission
{
    public long Id { get; set; }
    public long StudentId { get; set; }
    public long BranchId { get; set; }
    public long ProgramId { get; set; }
    public long TotalCourseFee { get; set; }
    public decimal DiscountPercentage { get; set; }
    public long DiscountAmount { get; set; }
    public long TotalPayable { get; set; }
    public DateTimeOffset AdmittedAt { get; set; }

    public Student Student { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public TrainingProgram Program { get; set; } = null!;
    public ICollection<AdmissionCourse> AdmissionCourses { get; set; } = new List<AdmissionCourse>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

public sealed class AdmissionCourse
{
    public long Id { get; set; }
    public long AdmissionId { get; set; }
    public long CourseId { get; set; }
    public string CourseNameSnapshot { get; set; } = string.Empty;
    public long OriginalFee { get; set; }
    public long AllocatedDiscount { get; set; }
    public long NetPayable { get; set; }

    public Admission Admission { get; set; } = null!;
    public Course Course { get; set; } = null!;
}
