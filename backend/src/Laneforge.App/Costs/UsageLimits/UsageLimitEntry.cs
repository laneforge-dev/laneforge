using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.UsageLimits;

namespace Laneforge.App.Costs.UsageLimits;

internal sealed record UsageLimitEntry(
    AgentId AgentId,
    UsageLimitReading? LastGood,
    DateTimeOffset? FetchedAt,
    UsageLimitReading? LastAttempt,
    DateTimeOffset? RefreshedAt,
    int Failures,
    DateTimeOffset NextRefreshAt)
{
    public static readonly DisplayText NotReadYet = DisplayText.Plain(TextCodes.UsageLimitsNotReadYet, "Laneforge has not read usage limits yet.");

    public static UsageLimitEntry Empty(AgentId agentId) => new(agentId, null, null, null, null, 0, DateTimeOffset.MinValue);

    public UsageLimitEntry Next(UsageLimitReading reading, DateTimeOffset now, UsageLimitsOptions options) =>
        reading.State == UsageLimitState.Available
            ? this with
            {
                LastGood = reading,
                FetchedAt = now,
                LastAttempt = reading,
                RefreshedAt = now,
                Failures = 0,
                NextRefreshAt = now + options.RefreshInterval
            }
            : this with
            {
                LastAttempt = reading,
                RefreshedAt = now,
                Failures = Failures + 1,
                NextRefreshAt = now + options.Backoff(Failures + 1)
            };

    public UsageLimitEntry Apply(UsageLimitReading update, DateTimeOffset now, UsageLimitsOptions options)
    {
        var merged = LastGood?.MergeUpdate(update) ?? update;
        return this with { LastGood = merged, FetchedAt = now, LastAttempt = merged, Failures = 0, NextRefreshAt = now + options.RefreshInterval };
    }

    public bool IsDue(DateTimeOffset now) => NextRefreshAt <= now;

    public bool IsThrottled(DateTimeOffset now, UsageLimitsOptions options) =>
        RefreshedAt is { } refreshedAt
        && now - refreshedAt < options.ManualRefreshThrottle
        && LastAttempt?.State is null or UsageLimitState.Available or UsageLimitState.RateLimited;
}
