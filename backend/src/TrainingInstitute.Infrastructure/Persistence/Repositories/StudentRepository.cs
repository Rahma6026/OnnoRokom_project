using Microsoft.EntityFrameworkCore;
using TrainingInstitute.Application.Abstractions;
using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Domain.Entities;
using TrainingInstitute.Domain.Exceptions;
using TrainingInstitute.Domain.Services;

namespace TrainingInstitute.Infrastructure.Persistence.Repositories;

public sealed class StudentRepository(AppDbContext db) : IStudentRepository
{
    public async Task<IReadOnlyList<CourseFeeInput>> GetProgramCoursesForAdmissionAsync(
        long programId,
        IReadOnlyList<long> courseIds,
        CancellationToken ct = default)
    {
        bool programExists = await db.Programs.AsNoTracking().AnyAsync(p => p.Id == programId, ct);
        if (!programExists)
        {
            throw new NotFoundException($"Program with ID {programId} was not found.");
        }

        var items = await db.ProgramCourses
            .AsNoTracking()
            .Where(pc => pc.ProgramId == programId && courseIds.Contains(pc.CourseId))
            .OrderBy(pc => pc.CourseId)
            .Select(pc => new CourseFeeInput(pc.CourseId, pc.Course.Name, pc.Course.CurrentFee))
            .ToListAsync(ct);

        return items;
    }

    public async Task<StudentDetailDto> CreateAdmissionAsync(
        string name,
        string mobile,
        long branchId,
        long programId,
        AdmissionCalculationResult calculation,
        DateTimeOffset admittedAt,
        CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var student = new Student
            {
                Name = name,
                Mobile = mobile,
                CreatedAt = admittedAt
            };
            db.Students.Add(student);
            await db.SaveChangesAsync(ct);

            var admission = new Admission
            {
                StudentId = student.Id,
                BranchId = branchId,
                ProgramId = programId,
                TotalCourseFee = calculation.TotalCourseFee,
                DiscountPercentage = calculation.DiscountPercentage,
                DiscountAmount = calculation.DiscountAmount,
                TotalPayable = calculation.TotalPayable,
                AdmittedAt = admittedAt
            };
            db.Admissions.Add(admission);
            await db.SaveChangesAsync(ct);

            foreach (var course in calculation.Courses)
            {
                db.AdmissionCourses.Add(new AdmissionCourse
                {
                    AdmissionId = admission.Id,
                    CourseId = course.CourseId,
                    CourseNameSnapshot = course.CourseName,
                    OriginalFee = course.OriginalFee,
                    AllocatedDiscount = course.AllocatedDiscount,
                    NetPayable = course.NetPayable
                });
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return (await GetDetailsByIdAsync(student.Id, ct))!;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<PagedResult<StudentListItemDto>> SearchPagedAsync(
        string? search,
        long? branchId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = db.Admissions
            .AsNoTracking()
            .AsQueryable();

        if (branchId.HasValue && branchId.Value > 0)
        {
            query = query.Where(a => a.BranchId == branchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string pattern = $"%{search}%";
            query = query.Where(a =>
                EF.Functions.ILike(a.Student.Name, pattern) ||
                EF.Functions.ILike(a.Student.Mobile, pattern));
        }

        int totalCount = await query.CountAsync(ct);
        int totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        var rows = await query
            .OrderByDescending(a => a.AdmittedAt)
            .ThenByDescending(a => a.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new
            {
                a.StudentId,
                AdmissionId = a.Id,
                StudentName = a.Student.Name,
                a.Student.Mobile,
                a.BranchId,
                BranchName = a.Branch.Name,
                a.ProgramId,
                ProgramName = a.Program.Name,
                a.TotalPayable,
                a.AdmittedAt,
                NetPaid = a.Payments
                    .Where(p => p.Reversal == null)
                    .Sum(p => (long?)p.Amount) ?? 0L
            })
            .ToListAsync(ct);

        var items = rows.Select(r => new StudentListItemDto(
            r.StudentId,
            r.AdmissionId,
            r.StudentName,
            r.Mobile,
            r.BranchId,
            r.BranchName,
            r.ProgramId,
            r.ProgramName,
            r.TotalPayable,
            r.NetPaid,
            r.TotalPayable - r.NetPaid,
            r.AdmittedAt)).ToList();

        return new PagedResult<StudentListItemDto>(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<StudentDetailDto?> GetDetailsByIdAsync(long studentId, CancellationToken ct = default)
    {
        var admission = await db.Admissions
            .AsNoTracking()
            .Include(a => a.Student)
            .Include(a => a.Branch)
            .Include(a => a.Program)
            .Include(a => a.AdmissionCourses)
            .Include(a => a.Payments)
                .ThenInclude(p => p.Branch)
            .Include(a => a.Payments)
                .ThenInclude(p => p.Reversal!)
                    .ThenInclude(r => r.OriginalBranch)
            .FirstOrDefaultAsync(a => a.StudentId == studentId, ct);

        if (admission is null)
        {
            return null;
        }

        var orderedPayments = admission.Payments
            .OrderByDescending(p => p.ReceivedAt)
            .ThenByDescending(p => p.Id)
            .Select(p => new PaymentItemDto(
                p.Id,
                p.BranchId,
                p.Branch.Name,
                p.ReceiptNumber,
                p.Amount,
                p.Note,
                p.ReceivedAt,
                p.Reversal is not null,
                p.Reversal is null
                    ? null
                    : new ReversalItemDto(
                        p.Reversal.Id,
                        p.Id,
                        p.ReceiptNumber,
                        p.Reversal.OriginalBranchId,
                        p.Reversal.OriginalBranch.Name,
                        p.Amount,
                        p.Reversal.Reason,
                        p.Reversal.ReversedAt)))
            .ToList();

        var reversals = orderedPayments
            .Where(p => p.Reversal is not null)
            .Select(p => p.Reversal!)
            .OrderByDescending(r => r.ReversedAt)
            .ThenByDescending(r => r.Id)
            .ToList();

        long totalReceived = admission.Payments.Sum(p => p.Amount);
        long totalReversed = admission.Payments.Where(p => p.Reversal is not null).Sum(p => p.Amount);
        long netPaid = totalReceived - totalReversed;
        long outstandingDue = admission.TotalPayable - netPaid;

        var courses = admission.AdmissionCourses
            .OrderBy(ac => ac.Id)
            .Select(ac => new AdmissionCourseDetailDto(
                ac.CourseId,
                ac.CourseNameSnapshot,
                ac.OriginalFee,
                ac.AllocatedDiscount,
                ac.NetPayable))
            .ToList();

        return new StudentDetailDto(
            admission.StudentId,
            admission.Id,
            admission.Student.Name,
            admission.Student.Mobile,
            admission.BranchId,
            admission.Branch.Name,
            admission.ProgramId,
            admission.Program.Name,
            admission.AdmittedAt,
            admission.TotalCourseFee,
            admission.DiscountPercentage,
            admission.DiscountAmount,
            admission.TotalPayable,
            totalReceived,
            totalReversed,
            netPaid,
            outstandingDue,
            courses,
            orderedPayments,
            reversals);
    }
}
