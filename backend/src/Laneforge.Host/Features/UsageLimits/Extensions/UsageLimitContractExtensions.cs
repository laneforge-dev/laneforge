using Laneforge.Contracts.Features.UsageLimits.Models;
using Laneforge.Core.Agents.UsageLimits;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.UsageLimits.Models;

namespace Laneforge.Host.Features.UsageLimits.Extensions;

internal static class UsageLimitContractExtensions
{
    private const string NotReadYet = "Laneforge has not read usage limits yet.";

    extension(UsageLimitEntry entry)
    {
        internal UsageLimitsSnapshotContract ToContract(DateTimeOffset now, TimeSpan staleAfter)
        {
            var attempt = entry.LastAttempt;
            var good = entry.LastGood;
            if (attempt is { State: UsageLimitState.SignedOut or UsageLimitState.ApiKey or UsageLimitState.Unsupported })
            {
                return Empty(entry, attempt.State.ToContract(), attempt.Message);
            }

            if (good is null)
            {
                return attempt is null
                    ? Empty(entry, UsageLimitStateContract.Unavailable, NotReadYet)
                    : Empty(entry, attempt.State.ToContract(), attempt.Message);
            }

            var failed = attempt is { State: not UsageLimitState.Available };
            var old = entry.FetchedAt is not { } fetchedAt || now - fetchedAt > staleAfter;
            return new UsageLimitsSnapshotContract(
                entry.Provider.ToContract(),
                failed || old ? UsageLimitStateContract.Stale : UsageLimitStateContract.Available,
                good.Plan,
                [.. good.Windows.Select(window => window.ToContract())],
                good.Credits is { } credits ? new UsageLimitCreditsContract(credits.HasCredits, credits.Unlimited, credits.Balance) : null,
                good.LimitReached,
                entry.FetchedAt,
                entry.RefreshedAt,
                failed ? attempt!.Message : null);
        }
    }

    extension(UsageLimitWindow window)
    {
        private UsageLimitWindowContract ToContract() =>
            new(window.Id, window.Kind.ToContract(), window.Label, window.UsedPercent, window.ResetsAt, window.WindowMinutes);
    }

    extension(UsageLimitWindowKind kind)
    {
        private UsageLimitWindowKindContract ToContract() => kind switch
        {
            UsageLimitWindowKind.Session => UsageLimitWindowKindContract.Session,
            UsageLimitWindowKind.Weekly => UsageLimitWindowKindContract.Weekly,
            UsageLimitWindowKind.WeeklyModel => UsageLimitWindowKindContract.WeeklyModel,
            _ => UsageLimitWindowKindContract.Other
        };
    }

    extension(UsageLimitState state)
    {
        private UsageLimitStateContract ToContract() => state switch
        {
            UsageLimitState.Available => UsageLimitStateContract.Available,
            UsageLimitState.SignedOut => UsageLimitStateContract.SignedOut,
            UsageLimitState.ApiKey => UsageLimitStateContract.ApiKey,
            UsageLimitState.Unsupported => UsageLimitStateContract.Unsupported,
            UsageLimitState.RateLimited => UsageLimitStateContract.RateLimited,
            _ => UsageLimitStateContract.Unavailable
        };
    }

    private static UsageLimitsSnapshotContract Empty(UsageLimitEntry entry, UsageLimitStateContract state, string? message) =>
        new(entry.Provider.ToContract(), state, null, [], null, false, entry.FetchedAt, entry.RefreshedAt, message);
}
