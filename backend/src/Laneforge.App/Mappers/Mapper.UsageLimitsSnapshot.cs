using Laneforge.Agents.Models.UsageLimits;
using Laneforge.App.Costs.UsageLimits;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static UsageLimitsSnapshotContract Map(UsageLimitEntry entry, DateTimeOffset now, TimeSpan staleAfter)
    {
        var attempt = entry.LastAttempt;
        var good = entry.LastGood;
        if (attempt is { State: UsageLimitState.SignedOut or UsageLimitState.ApiKey or UsageLimitState.Unsupported })
        {
            return EmptySnapshot(entry, Map(attempt.State), attempt.Message);
        }

        if (good is null)
        {
            return attempt is null
                ? EmptySnapshot(entry, UsageLimitStateContract.Unavailable, UsageLimitEntry.NotReadYet)
                : EmptySnapshot(entry, Map(attempt.State), attempt.Message);
        }

        var failed = attempt is { State: not UsageLimitState.Available };
        var old = entry.FetchedAt is not { } fetchedAt || now - fetchedAt > staleAfter;
        var effective = new EffectiveUsageLimitWindow[good.Windows.Count];
        var windows = new UsageLimitWindowContract[good.Windows.Count];
        for (var index = 0; index < windows.Length; index++)
        {
            effective[index] = EffectiveUsageLimitWindow.Of(good.Windows[index], entry.FetchedAt, now, staleAfter);
            windows[index] = Map(effective[index]);
            old |= effective[index].Status != UsageLimitWindowStatus.Current;
        }

        return new UsageLimitsSnapshotContract(
            entry.AgentId.Value,
            failed || old ? UsageLimitStateContract.Stale : UsageLimitStateContract.Available,
            good.Plan,
            windows,
            good.Credits is { } credits ? new UsageLimitCreditsContract(credits.HasCredits, credits.Unlimited, credits.Balance) : null,
            EffectiveUsageLimitWindow.IsReached(good, effective),
            entry.FetchedAt,
            entry.RefreshedAt,
            failed ? Map(attempt!.Message) : null);
    }

    private static UsageLimitsSnapshotContract EmptySnapshot(UsageLimitEntry entry, UsageLimitStateContract state, DisplayText? message) =>
        new(entry.AgentId.Value, state, null, [], null, false, entry.FetchedAt, entry.RefreshedAt, Map(message));
}
