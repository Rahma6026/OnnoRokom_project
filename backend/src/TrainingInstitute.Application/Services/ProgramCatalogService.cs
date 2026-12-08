using Microsoft.Extensions.Logging;
using TrainingInstitute.Application.Abstractions;
using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Domain.Exceptions;

namespace TrainingInstitute.Application.Services;

public sealed class ProgramCatalogService(
    IProgramRepository programRepository,
    ICacheService cache,
    IBangladeshClock clock,
    ILogger<ProgramCatalogService> logger)
{
    private static readonly TimeSpan ProgramCacheTtl = TimeSpan.FromMinutes(15);

    public async Task<IReadOnlyList<ProgramDto>> GetAllProgramsAsync(CancellationToken ct = default)
    {
        var cached = await cache.GetAsync<List<ProgramDto>>(CacheKeys.AllPrograms, ct);
        if (cached is not null)
        {
            return cached;
        }

        var programs = await programRepository.GetAllWithCoursesAsync(ct);
        await cache.SetAsync(CacheKeys.AllPrograms, programs.ToList(), ProgramCacheTtl, ct);
        return programs;
    }

    public async Task<ProgramDto> CreateProgramAsync(CreateProgramRequest request, CancellationToken ct = default)
    {
        string trimmedName = request.Name.Trim();
        if (await programRepository.ExistsByNameAsync(trimmedName, ct))
        {
            throw new ConflictException($"Program '{trimmedName}' already exists.");
        }

        var cleanedCourses = request.Courses
            .Select(c => new CourseInputItem(c.Name.Trim(), c.CurrentFee))
            .ToList();

        if (cleanedCourses.Select(c => c.Name.ToLowerInvariant()).Distinct().Count() != cleanedCourses.Count)
        {
            throw new DomainValidationException("Duplicate course names within the same program are not allowed.");
        }

        var created = await programRepository.CreateProgramWithCoursesAsync(
            trimmedName,
            string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            cleanedCourses,
            clock.UtcNow,
            ct);

        await cache.RemoveAsync(CacheKeys.AllPrograms, ct);
        logger.LogInformation("Created program {ProgramId} - {ProgramName} with {CourseCount} courses", created.Id, created.Name, created.Courses.Count);

        return created;
    }

    public async Task<ProgramDto> AddCoursesToProgramAsync(long programId, AddCoursesToProgramRequest request, CancellationToken ct = default)
    {
        var cleanedCourses = request.Courses
            .Select(c => new CourseInputItem(c.Name.Trim(), c.CurrentFee))
            .ToList();

        if (cleanedCourses.Select(c => c.Name.ToLowerInvariant()).Distinct().Count() != cleanedCourses.Count)
        {
            throw new DomainValidationException("Duplicate course names in request are not allowed.");
        }

        var updated = await programRepository.AddCoursesAsync(programId, cleanedCourses, clock.UtcNow, ct);
        await cache.RemoveAsync(CacheKeys.AllPrograms, ct);

        logger.LogInformation("Added {CourseCount} courses to program {ProgramId}", cleanedCourses.Count, programId);
        return updated;
    }

    public async Task<CourseDto> UpdateCourseFeeAsync(long courseId, UpdateCourseFeeRequest request, CancellationToken ct = default)
    {
        var updated = await programRepository.UpdateCourseFeeAsync(courseId, request.CurrentFee, clock.UtcNow, ct);
        await cache.RemoveAsync(CacheKeys.AllPrograms, ct);

        logger.LogInformation("Updated course {CourseId} ({CourseName}) fee to {NewFee} BDT", updated.Id, updated.Name, updated.CurrentFee);
        return updated;
    }
}
