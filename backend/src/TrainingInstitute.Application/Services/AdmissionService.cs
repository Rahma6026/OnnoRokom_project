using Microsoft.Extensions.Logging;
using TrainingInstitute.Application.Abstractions;
using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Domain.Exceptions;
using TrainingInstitute.Domain.Services;

namespace TrainingInstitute.Application.Services;

public sealed class AdmissionService(
    IBranchRepository branchRepository,
    IStudentRepository studentRepository,
    IBangladeshClock clock,
    ILogger<AdmissionService> logger)
{
    public async Task<StudentDetailDto> CreateAdmissionAsync(
        CreateStudentAdmissionRequest request,
        CancellationToken ct = default)
    {
        var branch = await branchRepository.GetByIdAsync(request.BranchId, ct);
        if (branch is null)
        {
            throw new NotFoundException($"Branch with ID {request.BranchId} was not found.");
        }

        var distinctCourseIds = request.CourseIds.Distinct().ToList();
        if (distinctCourseIds.Count != request.CourseIds.Count)
        {
            throw new DomainValidationException("Duplicate course IDs cannot be selected in a single admission.");
        }

        var courseFees = await studentRepository.GetProgramCoursesForAdmissionAsync(
            request.ProgramId,
            distinctCourseIds,
            ct);

        if (courseFees.Count != distinctCourseIds.Count)
        {
            throw new DomainValidationException("One or more selected courses do not belong to the selected program.");
        }

        var calculation = FinancialCalculator.CalculateAdmission(courseFees, request.DiscountPercentage);

        var created = await studentRepository.CreateAdmissionAsync(
            request.Name.Trim(),
            request.Mobile.Trim(),
            request.BranchId,
            request.ProgramId,
            calculation,
            clock.UtcNow,
            ct);

        logger.LogInformation(
            "Admitted student {StudentId} ({StudentName}) at branch {BranchId} into program {ProgramId}. TotalPayable={TotalPayable} BDT",
            created.StudentId, created.Name, created.BranchId, created.ProgramId, created.TotalPayable);

        return created;
    }

    public Task<PagedResult<StudentListItemDto>> SearchStudentsAsync(
        string? search,
        long? branchId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        int normalizedPage = page < 1 ? 1 : page;
        int normalizedPageSize = pageSize < 1 ? 20 : Math.Min(pageSize, 100);
        return studentRepository.SearchPagedAsync(search?.Trim(), branchId, normalizedPage, normalizedPageSize, ct);
    }

    public async Task<StudentDetailDto> GetStudentDetailsAsync(long studentId, CancellationToken ct = default)
    {
        var details = await studentRepository.GetDetailsByIdAsync(studentId, ct);
        if (details is null)
        {
            throw new NotFoundException($"Student with ID {studentId} was not found.");
        }

        return details;
    }
}
