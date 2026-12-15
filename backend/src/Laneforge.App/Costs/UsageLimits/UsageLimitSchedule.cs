using Laneforge.Agents.Models.UsageLimits;

namespace Laneforge.App.Costs.UsageLimits;

internal static class UsageLimitSchedule
{
    public const int MaximumBackoffExponent = 16;

    public static UsageLimitEntry Next(UsageLimitEntry entry, UsageLimitReading reading, DateTimeOffset now, UsageLimitsOptions options) =>
        reading.State == UsageLimitState.Available
            ? entry with
            {
                LastGood = reading,
                FetchedAt = now,
                LastAttempt = reading,
                RefreshedAt = now,
                Failures = 0,
                NextRefreshAt = now + options.RefreshInterval
            }
            : entry with
            {
                LastAttempt = reading,
                RefreshedAt = now,
                Failures = entry.Failures + 1,
                NextRefreshAt = now + Backoff(entry.Failures + 1, options)
            };

    public static UsageLimitEntry Apply(UsageLimitEntry entry, UsageLimitReading update, DateTimeOffset now)
    {
        var merged = entry.LastGood?.MergeUpdate(update) ?? update;
        return entry with { LastGood = merged, FetchedAt = now, LastAttempt = merged, Failures = 0 };
    }

    public static bool IsDue(UsageLimitEntry entry, DateTimeOffset now) => entry.NextRefreshAt <= now;

    public static bool IsThrottled(UsageLimitEntry entry, DateTimeOffset now, UsageLimitsOptions options) =>
        entry.RefreshedAt is { } refreshedAt
        && now - refreshedAt < options.ManualRefreshThrottle
        && entry.LastAttempt?.State is null or UsageLimitState.Available or UsageLimitState.RateLimited;

    public static TimeSpan Backoff(int failures, UsageLimitsOptions options)
    {
        var factor = Math.Pow(2, Math.Min(failures, MaximumBackoffExponent));
        return options.RefreshInterval.TotalSeconds * factor >= options.MaximumBackoff.TotalSeconds
            ? options.MaximumBackoff
            : options.RefreshInterval * factor;
    }
}
