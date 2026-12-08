using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Application.Validators;
using TrainingInstitute.Infrastructure.Time;

namespace TrainingInstitute.UnitTests;

public sealed class BangladeshClockAndValidatorTests
{
    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    [Fact]
    public void GetDhakaDayUtcRange_ReturnsExactUtcBoundariesForBangladeshDay()
    {
        var clock = new BangladeshClock(new FixedTimeProvider(DateTimeOffset.UtcNow));
        var dhakaDate = new DateOnly(2027, 3, 15);

        var (startUtc, endUtc) = clock.GetDhakaDayUtcRange(dhakaDate);

        // 2027-03-15 00:00:00 +06:00 == 2027-03-14 18:00:00 UTC
        Assert.Equal(new DateTimeOffset(2027, 3, 14, 18, 0, 0, TimeSpan.Zero), startUtc);
        Assert.Equal(new DateTimeOffset(2027, 3, 15, 18, 0, 0, TimeSpan.Zero), endUtc);
    }

    [Fact]
    public void ToDhakaDate_HandlesMidnightBoundaryCorrectly()
    {
        var clock = new BangladeshClock();

        var justBeforeDhakaMidnight = new DateTimeOffset(2027, 3, 14, 17, 59, 59, TimeSpan.Zero); // 23:59:59 +06
        var exactDhakaMidnight = new DateTimeOffset(2027, 3, 14, 18, 0, 0, TimeSpan.Zero);      // 00:00:00 +06

        Assert.Equal(new DateOnly(2027, 3, 14), clock.ToDhakaDate(justBeforeDhakaMidnight));
        Assert.Equal(new DateOnly(2027, 3, 15), clock.ToDhakaDate(exactDhakaMidnight));
    }

    [Fact]
    public void Validators_RejectZeroNegativePaymentsAndBlankReversalReasons()
    {
        var paymentValidator = new CreatePaymentRequestValidator();
        Assert.False(paymentValidator.Validate(new CreatePaymentRequest(1, 0, null)).IsValid);
        Assert.False(paymentValidator.Validate(new CreatePaymentRequest(1, -500, null)).IsValid);
        Assert.True(paymentValidator.Validate(new CreatePaymentRequest(1, 500, "Cash")).IsValid);

        var reversalValidator = new ReversePaymentRequestValidator();
        Assert.False(reversalValidator.Validate(new ReversePaymentRequest("   ")).IsValid);
        Assert.True(reversalValidator.Validate(new ReversePaymentRequest("Wrong amount")).IsValid);
    }
}
