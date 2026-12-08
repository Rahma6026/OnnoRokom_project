namespace TrainingInstitute.Application.DTOs;

public sealed record CreateBranchRequest(string Name, string? Address);

public sealed record BranchDto(
    long Id,
    string Code,
    string Name,
    string? Address,
    DateTimeOffset CreatedAt);

public sealed record CourseInputItem(string Name, long CurrentFee);

public sealed record CreateProgramRequest(
    string Name,
    string? Description,
    IReadOnlyList<CourseInputItem> Courses);

public sealed record AddCoursesToProgramRequest(IReadOnlyList<CourseInputItem> Courses);

public sealed record UpdateCourseFeeRequest(long CurrentFee);

public sealed record CourseDto(
    long Id,
    long ProgramId,
    string Name,
    long CurrentFee,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record ProgramDto(
    long Id,
    string Name,
    string? Description,
    DateTimeOffset CreatedAt,
    IReadOnlyList<CourseDto> Courses);
