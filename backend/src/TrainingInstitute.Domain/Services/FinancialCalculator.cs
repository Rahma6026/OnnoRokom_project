using TrainingInstitute.Domain.Exceptions;

namespace TrainingInstitute.Domain.Services;

public sealed record CourseFeeInput(long CourseId, string CourseName, long OriginalFee);

public sealed record AllocatedCourseBreakdown(
    long CourseId,
    string CourseName,
    long OriginalFee,
    long AllocatedDiscount,
    long NetPayable);

public sealed record AdmissionCalculationResult(
    long TotalCourseFee,
    decimal DiscountPercentage,
    long DiscountAmount,
    long TotalPayable,
    IReadOnlyList<AllocatedCourseBreakdown> Courses);

public static class FinancialCalculator
{
    public const long MaxSequencePerBranch = 9_999_999;

    public static void ValidateDiscountPercentage(decimal discountPercentage)
    {
        if (discountPercentage < 0m || discountPercentage > 100m)
        {
            throw new DomainValidationException("Discount percentage must be between 0 and 100.");
        }

        if (decimal.Round(discountPercentage, 2) != discountPercentage)
        {
            throw new DomainValidationException("Discount percentage cannot have more than 2 decimal places.");
        }
    }

    public static long CalculateDiscountAmount(long totalCourseFee, decimal discountPercentage)
    {
        if (totalCourseFee < 0)
        {
            throw new DomainValidationException("Total course fee cannot be negative.");
        }

        ValidateDiscountPercentage(discountPercentage);

        if (totalCourseFee == 0 || discountPercentage == 0m)
        {
            return 0;
        }

        decimal rawDiscount = totalCourseFee * discountPercentage / 100m;
        return (long)Math.Round(rawDiscount, 0, MidpointRounding.AwayFromZero);
    }

    public static AdmissionCalculationResult CalculateAdmission(
        IReadOnlyList<CourseFeeInput> courses,
        decimal discountPercentage)
    {
        if (courses.Count == 0)
        {
            throw new DomainValidationException("At least one course must be selected for admission.");
        }

        ValidateDiscountPercentage(discountPercentage);

        foreach (var course in courses)
        {
            if (course.OriginalFee < 0)
            {
                throw new DomainValidationException($"Course fee for '{course.CourseName}' cannot be negative.");
            }
        }

        long totalCourseFee = courses.Sum(c => c.OriginalFee);
        long totalDiscount = CalculateDiscountAmount(totalCourseFee, discountPercentage);
        long totalPayable = totalCourseFee - totalDiscount;

        var allocated = AllocateDiscounts(courses, totalCourseFee, totalDiscount);

        return new AdmissionCalculationResult(
            totalCourseFee,
            discountPercentage,
            totalDiscount,
            totalPayable,
            allocated);
    }

    private static IReadOnlyList<AllocatedCourseBreakdown> AllocateDiscounts(
        IReadOnlyList<CourseFeeInput> courses,
        long totalCourseFee,
        long totalDiscount)
    {
        if (totalCourseFee == 0 || totalDiscount == 0)
        {
            return courses
                .Select(c => new AllocatedCourseBreakdown(c.CourseId, c.CourseName, c.OriginalFee, 0, c.OriginalFee))
                .ToList();
        }

        // Largest-remainder (Hamilton) allocation guarantees integer course discounts sum strictly to totalDiscount.
        var temp = new (CourseFeeInput Course, long FloorDiscount, decimal Remainder)[courses.Count];
        long floorSum = 0;

        for (int i = 0; i < courses.Count; i++)
        {
            var c = courses[i];
            decimal exact = (decimal)c.OriginalFee * totalDiscount / totalCourseFee;
            long floorVal = (long)Math.Floor(exact);
            if (floorVal > c.OriginalFee)
            {
                floorVal = c.OriginalFee;
            }
            floorSum += floorVal;
            temp[i] = (c, floorVal, exact - floorVal);
        }

        long remaining = totalDiscount - floorSum;
        var allocation = temp.Select(t => t.FloorDiscount).ToArray();

        if (remaining > 0)
        {
            var order = Enumerable.Range(0, temp.Length)
                .OrderByDescending(i => temp[i].Remainder)
                .ThenByDescending(i => temp[i].Course.OriginalFee)
                .ThenBy(i => temp[i].Course.CourseId);

            foreach (int idx in order)
            {
                if (remaining == 0) break;
                if (allocation[idx] < temp[idx].Course.OriginalFee)
                {
                    allocation[idx]++;
                    remaining--;
                }
            }
        }

        var result = new List<AllocatedCourseBreakdown>(courses.Count);
        for (int i = 0; i < courses.Count; i++)
        {
            var c = courses[i];
            long discount = allocation[i];
            result.Add(new AllocatedCourseBreakdown(
                c.CourseId,
                c.CourseName,
                c.OriginalFee,
                discount,
                c.OriginalFee - discount));
        }

        return result;
    }

    public static string FormatReceiptNumber(string branchCode, long sequenceNumber)
    {
        if (string.IsNullOrWhiteSpace(branchCode) || branchCode.Length != 3 || !branchCode.All(char.IsAsciiDigit))
        {
            throw new DomainValidationException("Branch code must be a 3-digit numeric string.");
        }

        if (sequenceNumber < 1 || sequenceNumber > MaxSequencePerBranch)
        {
            throw new ConflictException($"Receipt sequence limit exceeded for branch {branchCode}.");
        }

        return $"{branchCode}{sequenceNumber:D7}";
    }
}
