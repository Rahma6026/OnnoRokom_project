using TrainingInstitute.Domain.Exceptions;
using TrainingInstitute.Domain.Services;

namespace TrainingInstitute.UnitTests;

public sealed class FinancialCalculatorTests
{
    [Fact]
    public void CalculateDiscountAmount_ZeroDiscount_ReturnsZero()
    {
        long discount = FinancialCalculator.CalculateDiscountAmount(25000, 0m);
        Assert.Equal(0, discount);
    }

    [Fact]
    public void CalculateDiscountAmount_FullDiscount_EqualsTotalFee()
    {
        long discount = FinancialCalculator.CalculateDiscountAmount(25000, 100m);
        Assert.Equal(25000, discount);
    }

    [Theory]
    [InlineData(1750, 5.00, 88)]   // 87.5 -> 88 (midpoint away from zero)
    [InlineData(1730, 5.00, 87)]   // 86.5 -> 87 (proves AwayFromZero, NOT ToEven)
    [InlineData(25000, 15.00, 3750)]
    [InlineData(10001, 15.25, 1525)] // 1525.1525 -> 1525
    public void CalculateDiscountAmount_MidpointAndDecimals_RoundsAwayFromZero(
        long totalFee, decimal discountPct, long expectedDiscount)
    {
        long actual = FinancialCalculator.CalculateDiscountAmount(totalFee, discountPct);
        Assert.Equal(expectedDiscount, actual);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    [InlineData(12.345)]
    public void CalculateDiscountAmount_InvalidDiscount_ThrowsDomainValidationException(decimal invalidPct)
    {
        Assert.Throws<DomainValidationException>(() =>
            FinancialCalculator.CalculateDiscountAmount(10000, invalidPct));
    }

    [Fact]
    public void CalculateAdmission_SingleAndMultiCourse_AllocatesExactTotalDiscount()
    {
        var courses = new List<CourseFeeInput>
        {
            new(1, "Course A", 3333),
            new(2, "Course B", 3333),
            new(3, "Course C", 3334),
        };

        var result = FinancialCalculator.CalculateAdmission(courses, 10m); // 10,000 * 10% = 1,000

        Assert.Equal(10000, result.TotalCourseFee);
        Assert.Equal(1000, result.DiscountAmount);
        Assert.Equal(9000, result.TotalPayable);
        Assert.Equal(result.DiscountAmount, result.Courses.Sum(c => c.AllocatedDiscount));
        Assert.Equal(result.TotalPayable, result.Courses.Sum(c => c.NetPayable));
    }

    [Fact]
    public void CalculateAdmission_EmptyCourses_ThrowsDomainValidationException()
    {
        Assert.Throws<DomainValidationException>(() =>
            FinancialCalculator.CalculateAdmission([], 10m));
    }

    [Theory]
    [InlineData("001", 1, "0010000001")]
    [InlineData("012", 42, "0120000042")]
    [InlineData("999", 9999999, "9999999999")]
    public void FormatReceiptNumber_ProducesExact10DigitsWithBranchPrefix(
        string branchCode, long seq, string expected)
    {
        string receipt = FinancialCalculator.FormatReceiptNumber(branchCode, seq);
        Assert.Equal(10, receipt.Length);
        Assert.Equal(expected, receipt);
    }
}
