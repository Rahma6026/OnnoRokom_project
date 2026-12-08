using TrainingInstitute.Application.Abstractions;

namespace TrainingInstitute.Infrastructure.Time;

public sealed class BangladeshClock : IBangladeshClock
{
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _dhakaTimeZone;

    public BangladeshClock(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
        _dhakaTimeZone = ResolveDhakaTimeZone();
    }

    public DateTimeOffset UtcNow => _timeProvider.GetUtcNow();

    public DateOnly TodayDhaka => ToDhakaDate(UtcNow);

    public (DateTimeOffset StartUtc, DateTimeOffset EndUtc) GetDhakaDayUtcRange(DateOnly dhakaDate)
    {
        var startLocal = dhakaDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var endLocal = dhakaDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);

        TimeSpan offset = _dhakaTimeZone.GetUtcOffset(startLocal);
        var startDhaka = new DateTimeOffset(startLocal, offset);
        var endDhaka = new DateTimeOffset(endLocal, _dhakaTimeZone.GetUtcOffset(endLocal));

        return (startDhaka.ToUniversalTime(), endDhaka.ToUniversalTime());
    }

    public DateTimeOffset ToDhakaTime(DateTimeOffset utcTime)
    {
        return TimeZoneInfo.ConvertTime(utcTime.ToUniversalTime(), _dhakaTimeZone);
    }

    public DateOnly ToDhakaDate(DateTimeOffset utcTime)
    {
        var dhakaTime = ToDhakaTime(utcTime);
        return DateOnly.FromDateTime(dhakaTime.DateTime);
    }

    private static TimeZoneInfo ResolveDhakaTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka");
        }
        catch (TimeZoneNotFoundException)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Bangladesh Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.CreateCustomTimeZone("Asia/Dhaka", TimeSpan.FromHours(6), "Bangladesh Standard Time", "BDT");
            }
        }
    }
}
