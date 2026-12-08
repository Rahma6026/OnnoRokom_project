namespace TrainingInstitute.Application.Abstractions;

public interface IBangladeshClock
{
    DateTimeOffset UtcNow { get; }
    DateOnly TodayDhaka { get; }
    (DateTimeOffset StartUtc, DateTimeOffset EndUtc) GetDhakaDayUtcRange(DateOnly dhakaDate);
    DateTimeOffset ToDhakaTime(DateTimeOffset utcTime);
    DateOnly ToDhakaDate(DateTimeOffset utcTime);
}

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default);
    Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default);
    Task RemoveAsync(string key, CancellationToken ct = default);
}

public static class CacheKeys
{
    public const string AllBranches = "ti:v1:branches:all";
    public const string AllPrograms = "ti:v1:programs:all";
}
