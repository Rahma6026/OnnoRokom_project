namespace TrainingInstitute.Domain.Entities;

public sealed class TrainingProgram
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<ProgramCourse> ProgramCourses { get; set; } = new List<ProgramCourse>();
}

public sealed class Course
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public long CurrentFee { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ProgramCourse? ProgramCourse { get; set; }
}

public sealed class ProgramCourse
{
    public long Id { get; set; }
    public long ProgramId { get; set; }
    public long CourseId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public TrainingProgram Program { get; set; } = null!;
    public Course Course { get; set; } = null!;
}
