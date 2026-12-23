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

    public UsageLimitEntry Next(UsageLimitReading reading, DateTimeOffset now, UsageLimitsOptions options)
    {
        if (reading.State != UsageLimitState.Available)
        {
            var failures = Failures + 1;
            var backoff = options.Backoff(failures);
            var retry = LastGood?.HasResetWindow(now) == true && options.RefreshInterval < backoff ? options.RefreshInterval : backoff;
            return this with
            {
                LastAttempt = reading,
                RefreshedAt = now,
                Failures = failures,
                NextRefreshAt = BeforeReset(LastGood, now, now + retry, options)
            };
        }

        var observed = reading.ObservedBy(now, UsageLimitSource.Probe);
        var good = observed.Windows.Count == 0 && observed.LimitReached && LastGood is not null
            ? LastGood.MergeUpdate(observed)
            : observed.ReconcileWith(LastGood, now);
        return this with
        {
            LastGood = good,
            FetchedAt = now,
            LastAttempt = good,
            RefreshedAt = now,
            Failures = 0,
            NextRefreshAt = Schedule(good, now, FetchedAt, options)
        };
    }

    public UsageLimitEntry Apply(UsageLimitReading update, DateTimeOffset now, UsageLimitsOptions options)
    {
        var observed = update.ObservedBy(now, UsageLimitSource.Session);
        var merged = LastGood?.MergeUpdate(observed.ReconcileWith(LastGood, now)) ?? observed;
        return this with
        {
            LastGood = merged,
            FetchedAt = now,
            LastAttempt = merged,
            Failures = 0,
            NextRefreshAt = Schedule(merged, now, FetchedAt, options)
        };
    }

    private static DateTimeOffset Schedule(UsageLimitReading good, DateTimeOffset now, DateTimeOffset? previousFetch, UsageLimitsOptions options)
    {
        var next = now + options.RefreshInterval;
        if (good.OldestObservation(previousFetch ?? now) is { } oldest)
        {
            var beforeStale = oldest + options.StaleAfter - options.CheckInterval;
            if (beforeStale < next)
            {
                next = beforeStale < now ? now : beforeStale;
            }
        }

        return BeforeReset(good, now, next, options);
    }

    private static DateTimeOffset BeforeReset(UsageLimitReading? good, DateTimeOffset now, DateTimeOffset planned, UsageLimitsOptions options) =>
        good?.NextResetAfter(now) is { } reset && reset + options.ResetRefreshDelay < planned ? reset + options.ResetRefreshDelay : planned;

    public bool IsDue(DateTimeOffset now) => NextRefreshAt <= now;

    public bool IsThrottled(DateTimeOffset now, UsageLimitsOptions options) =>
        RefreshedAt is { } refreshedAt
        && now - refreshedAt < options.ManualRefreshThrottle
        && LastAttempt?.State is null or UsageLimitState.Available or UsageLimitState.RateLimited;
}
