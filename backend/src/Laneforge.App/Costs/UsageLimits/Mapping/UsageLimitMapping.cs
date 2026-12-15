using Laneforge.Agents.Models.UsageLimits;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.UsageLimits.Mapping;

internal static class UsageLimitMapping
{
    public const string NotReadYet = "Laneforge has not read usage limits yet.";

    public static UsageLimitsSnapshotContract ToContract(UsageLimitEntry entry, DateTimeOffset now, TimeSpan staleAfter)
    {
        var attempt = entry.LastAttempt;
        var good = entry.LastGood;
        if (attempt is { State: UsageLimitState.SignedOut or UsageLimitState.ApiKey or UsageLimitState.Unsupported })
        {
            return Empty(entry, ToContract(attempt.State), attempt.Message);
        }

        if (good is null)
        {
            return attempt is null
                ? Empty(entry, UsageLimitStateContract.Unavailable, NotReadYet)
                : Empty(entry, ToContract(attempt.State), attempt.Message);
        }

        var failed = attempt is { State: not UsageLimitState.Available };
        var old = entry.FetchedAt is not { } fetchedAt || now - fetchedAt > staleAfter;
        var windows = new UsageLimitWindowContract[good.Windows.Count];
        for (var index = 0; index < windows.Length; index++)
        {
            windows[index] = ToContract(good.Windows[index]);
        }

        return new UsageLimitsSnapshotContract(
            entry.AgentId.Value,
            failed || old ? UsageLimitStateContract.Stale : UsageLimitStateContract.Available,
            good.Plan,
            windows,
            good.Credits is { } credits ? new UsageLimitCreditsContract(credits.HasCredits, credits.Unlimited, credits.Balance) : null,
            good.LimitReached,
            entry.FetchedAt,
            entry.RefreshedAt,
            failed ? attempt!.Message : null);
    }

    public static UsageLimitStateContract ToContract(UsageLimitState state) =>
        Enum.TryParse<UsageLimitStateContract>(state.ToString(), out var mapped) ? mapped : UsageLimitStateContract.Unavailable;

    public static UsageLimitWindowKindContract ToContract(UsageLimitWindowKind kind) =>
        Enum.TryParse<UsageLimitWindowKindContract>(kind.ToString(), out var mapped) ? mapped : UsageLimitWindowKindContract.Other;

    public static UsageLimitWindowContract ToContract(UsageLimitWindow window) =>
        new(window.Id, ToContract(window.Kind), window.Label, window.UsedPercent, window.ResetsAt, window.WindowMinutes);

    private static UsageLimitsSnapshotContract Empty(UsageLimitEntry entry, UsageLimitStateContract state, string? message) =>
        new(entry.AgentId.Value, state, null, [], null, false, entry.FetchedAt, entry.RefreshedAt, message);
}
