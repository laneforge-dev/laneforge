using Laneforge.Agents.Codex.Protocol.RateLimits;
using Laneforge.Agents.Codex.Protocol.Responses;
using Laneforge.Agents.Common.UsageLimits;

namespace Laneforge.Agents.Codex.UsageLimits;

internal static class CodexRateLimitsMapper
{
    private const string MainLimitId = "codex";
    private const string Unlimited = "unlimited";

    public static UsageLimitReading FromResult(RateLimitsReadResult? result)
    {
        if (result is null)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, "Codex returned usage limits Laneforge cannot read.");
        }

        var main = result.RateLimits;
        var mainId = main?.LimitId ?? MainLimitId;
        var windows = new List<UsageLimitWindow>();
        if (main is not null)
        {
            AddWindows(main with { LimitId = mainId }, true, windows, false);
        }

        if (result.RateLimitsByLimitId is { } byId)
        {
            var keys = new List<string>(byId.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (var key in keys)
            {
                if (string.Equals(key, mainId, StringComparison.Ordinal))
                {
                    continue;
                }

                var other = byId[key];
                AddWindows(other with { LimitId = other.LimitId ?? key }, false, windows, true);
            }
        }

        if (windows.Count == 0 && main?.Credits is null)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unsupported, "Codex did not report usage limits for this account.");
        }

        return new UsageLimitReading(
            UsageLimitState.Available,
            main?.PlanType,
            windows,
            Credits(main?.Credits),
            IsLimitReached(main) || result.OrdinaryUsageAllowed == false,
            null);
    }

    public static UsageLimitReading? FromUpdate(CodexRateLimitSnapshot? snapshot)
    {
        if (snapshot is null)
        {
            return null;
        }

        var isMain = snapshot.LimitId is null || string.Equals(snapshot.LimitId, MainLimitId, StringComparison.Ordinal);
        var windows = new List<UsageLimitWindow>();
        AddWindows(snapshot with { LimitId = snapshot.LimitId ?? MainLimitId }, isMain, windows, false);
        return new UsageLimitReading(
            UsageLimitState.Available,
            isMain ? snapshot.PlanType : null,
            windows,
            isMain ? Credits(snapshot.Credits) : null,
            IsLimitReached(snapshot),
            null);
    }

    public static UsageLimitReading FromError(string message)
    {
        if (message.Contains("chatgpt authentication required", StringComparison.OrdinalIgnoreCase))
        {
            return UsageLimitReading.Failed(UsageLimitState.ApiKey, "Codex uses an API key. Usage limits are only available with a ChatGPT sign-in.");
        }

        if (message.Contains("authentication required", StringComparison.OrdinalIgnoreCase))
        {
            return UsageLimitReading.Failed(UsageLimitState.SignedOut, "Sign in to Codex to see usage limits.");
        }

        if (message.Contains("429", StringComparison.Ordinal)
            || message.Contains("too many requests", StringComparison.OrdinalIgnoreCase)
            || message.Contains("rate limited", StringComparison.OrdinalIgnoreCase))
        {
            return UsageLimitReading.Failed(UsageLimitState.RateLimited, "Codex is rate limiting usage requests. Laneforge retries later.");
        }

        return UsageLimitReading.Failed(UsageLimitState.Unavailable, "Codex could not read usage limits.");
    }

    private static void AddWindows(CodexRateLimitSnapshot snapshot, bool isMain, List<UsageLimitWindow> windows, bool skipExisting)
    {
        Add(Window(snapshot, snapshot.Primary, "primary", isMain), windows, skipExisting);
        Add(Window(snapshot, snapshot.Secondary, "secondary", isMain), windows, skipExisting);
        if (snapshot.IndividualLimit is { RemainingPercent: { } remaining } limit
            && !string.Equals(limit.Limit, Unlimited, StringComparison.OrdinalIgnoreCase))
        {
            Add(new UsageLimitWindow($"{snapshot.LimitId}:spend", UsageLimitWindowKind.Other, "Spend limit", 100 - remaining, ResetsAt(limit.ResetsAt), null), windows, skipExisting);
        }
    }

    private static void Add(UsageLimitWindow? window, List<UsageLimitWindow> windows, bool skipExisting)
    {
        if (window is null)
        {
            return;
        }

        if (skipExisting)
        {
            foreach (var existing in windows)
            {
                if (existing.Id == window.Id)
                {
                    return;
                }
            }
        }

        windows.Add(window);
    }

    private static UsageLimitWindow? Window(CodexRateLimitSnapshot snapshot, CodexRateLimitWindow? window, string slot, bool isMain)
    {
        if (window?.UsedPercent is not { } usedPercent)
        {
            return null;
        }

        var minutes = window.WindowDurationMins is { } duration and > 0 and <= int.MaxValue ? (int)duration : (int?)null;
        var weekly = UsageLimitLabels.IsWeekly(minutes);
        UsageLimitWindowKind kind;
        string label;
        if (isMain)
        {
            var isWeeklySlot = weekly || slot == "secondary";
            kind = isWeeklySlot ? UsageLimitWindowKind.Weekly : UsageLimitWindowKind.Session;
            label = isWeeklySlot ? weekly ? "Weekly" : UsageLimitLabels.Duration(minutes) : UsageLimitLabels.Window(minutes);
        }
        else
        {
            kind = weekly ? UsageLimitWindowKind.WeeklyModel : UsageLimitWindowKind.Other;
            label = $"{snapshot.LimitName ?? snapshot.LimitId} · {UsageLimitLabels.Duration(minutes)}";
        }

        return new UsageLimitWindow($"{snapshot.LimitId}:{slot}", kind, label, usedPercent, ResetsAt(window.ResetsAt), minutes);
    }

    private static DateTimeOffset? ResetsAt(long? seconds) =>
        seconds is { } value and > 0 ? DateTimeOffset.FromUnixTimeSeconds(value) : null;

    private static UsageLimitCredits? Credits(CodexCreditsSnapshot? credits) =>
        credits is null ? null : new UsageLimitCredits(credits.HasCredits ?? false, credits.Unlimited ?? false, credits.Balance);

    private static bool IsLimitReached(CodexRateLimitSnapshot? snapshot) =>
        snapshot?.RateLimitReachedType is { Length: > 0 } || snapshot?.SpendControlReached == true;
}
