using Microsoft.EntityFrameworkCore;
using TrainingInstitute.Application.Abstractions;
using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Domain.Entities;
using TrainingInstitute.Domain.Exceptions;

namespace TrainingInstitute.Infrastructure.Persistence.Repositories;

public sealed class ProgramRepository(AppDbContext db) : IProgramRepository
{
    public async Task<IReadOnlyList<ProgramDto>> GetAllWithCoursesAsync(CancellationToken ct = default)
    {
        var programs = await db.Programs
            .AsNoTracking()
            .Include(p => p.ProgramCourses)
                .ThenInclude(pc => pc.Course)
            .OrderBy(p => p.Id)
            .ToListAsync(ct);

        return programs.Select(MapProgram).ToList();
    }

    public async Task<ProgramDto?> GetByIdWithCoursesAsync(long programId, CancellationToken ct = default)
    {
        var program = await db.Programs
            .AsNoTracking()
            .Include(p => p.ProgramCourses)
                .ThenInclude(pc => pc.Course)
            .FirstOrDefaultAsync(p => p.Id == programId, ct);

        return program is null ? null : MapProgram(program);
    }

    public async Task<bool> ExistsByNameAsync(string name, CancellationToken ct = default)
    {
        return await db.Programs
            .AsNoTracking()
            .AnyAsync(p => p.Name.ToLower() == name.ToLower(), ct);
    }

    public async Task<ProgramDto> CreateProgramWithCoursesAsync(
        string name,
        string? description,
        IReadOnlyList<CourseInputItem> courses,
        DateTimeOffset now,
        CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var program = new TrainingProgram
            {
                Name = name,
                Description = description,
                CreatedAt = now
            };
            db.Programs.Add(program);
            await db.SaveChangesAsync(ct);

            foreach (var item in courses)
            {
                var course = new Course
                {
                    Name = item.Name,
                    CurrentFee = item.CurrentFee,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                db.Courses.Add(course);
                await db.SaveChangesAsync(ct);

                db.ProgramCourses.Add(new ProgramCourse
                {
                    ProgramId = program.Id,
                    CourseId = course.Id,
                    CreatedAt = now
                });
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return (await GetByIdWithCoursesAsync(program.Id, ct))!;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<ProgramDto> AddCoursesAsync(
        long programId,
        IReadOnlyList<CourseInputItem> courses,
        DateTimeOffset now,
        CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var program = await db.Programs
                .Include(p => p.ProgramCourses)
                    .ThenInclude(pc => pc.Course)
                .FirstOrDefaultAsync(p => p.Id == programId, ct);

            if (program is null)
            {
                throw new NotFoundException($"Program with ID {programId} was not found.");
            }

            var existingNames = program.ProgramCourses
                .Select(pc => pc.Course.Name.ToLowerInvariant())
                .ToHashSet();

            foreach (var item in courses)
            {
                if (existingNames.Contains(item.Name.ToLowerInvariant()))
                {
                    throw new ConflictException($"Course '{item.Name}' already exists in program '{program.Name}'.");
                }

                var course = new Course
                {
                    Name = item.Name,
                    CurrentFee = item.CurrentFee,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                db.Courses.Add(course);
                await db.SaveChangesAsync(ct);

                db.ProgramCourses.Add(new ProgramCourse
                {
                    ProgramId = program.Id,
                    CourseId = course.Id,
                    CreatedAt = now
                });
                existingNames.Add(item.Name.ToLowerInvariant());
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return (await GetByIdWithCoursesAsync(program.Id, ct))!;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<CourseDto> UpdateCourseFeeAsync(
        long courseId,
        long newFee,
        DateTimeOffset now,
        CancellationToken ct = default)
    {
        var course = await db.Courses
            .Include(c => c.ProgramCourse)
            .FirstOrDefaultAsync(c => c.Id == courseId, ct);

        if (course is null)
        {
            throw new NotFoundException($"Course with ID {courseId} was not found.");
        }

        course.CurrentFee = newFee;
        course.UpdatedAt = now;
        await db.SaveChangesAsync(ct);

        return new CourseDto(
            course.Id,
            course.ProgramCourse?.ProgramId ?? 0,
            course.Name,
            course.CurrentFee,
            course.CreatedAt,
            course.UpdatedAt);
    }

    private static ProgramDto MapProgram(TrainingProgram p)
    {
        var courses = p.ProgramCourses
            .OrderBy(pc => pc.Course.Id)
            .Select(pc => new CourseDto(
                pc.Course.Id,
                p.Id,
                pc.Course.Name,
                pc.Course.CurrentFee,
                pc.Course.CreatedAt,
                pc.Course.UpdatedAt))
            .ToList();

        return new ProgramDto(p.Id, p.Name, p.Description, p.CreatedAt, courses);
    }
}
