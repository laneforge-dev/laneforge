using Laneforge.Core.Agents.Codex.Protocol.JsonRpc;
using Laneforge.Core.Agents.Codex.Protocol.RateLimits;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Agents.UsageLimits;

namespace Laneforge.Core.Agents.Codex;

internal static class CodexRateLimitsMapper
{
    private const string MainLimitId = "codex";
    private const string Unlimited = "unlimited";

    public static UsageLimitReading FromReadResponse(JsonRpcMessage? response)
    {
        if (response is null)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, "Codex did not answer the usage request.");
        }

        if (response.Error is { } error)
        {
            return FromError(error.Message ?? string.Empty);
        }

        if (JsonLine.TryRead(response.Result, CodexJsonContext.Default.RateLimitsReadResult) is not { } result)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, "Codex returned usage limits Laneforge cannot read.");
        }

        var main = result.RateLimits;
        var mainId = main?.LimitId ?? MainLimitId;
        var others = (result.RateLimitsByLimitId ?? new Dictionary<string, CodexRateLimitSnapshot>())
            .Where(pair => !string.Equals(pair.Key, mainId, StringComparison.Ordinal))
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => pair.Value with { LimitId = pair.Value.LimitId ?? pair.Key });

        List<UsageLimitWindow> windows = [];
        if (main is not null)
        {
            windows.AddRange(Windows(main with { LimitId = mainId }, isMain: true));
        }

        foreach (var other in others)
        {
            windows.AddRange(Windows(other, isMain: false).Where(window => windows.All(existing => existing.Id != window.Id)));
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
        var normalized = snapshot with { LimitId = snapshot.LimitId ?? MainLimitId };
        return new UsageLimitReading(
            UsageLimitState.Available,
            isMain ? snapshot.PlanType : null,
            [.. Windows(normalized, isMain)],
            isMain ? Credits(snapshot.Credits) : null,
            IsLimitReached(snapshot),
            null);
    }

    private static UsageLimitReading FromError(string message)
    {
        if (message.Contains("chatgpt authentication required", StringComparison.OrdinalIgnoreCase))
        {
            return UsageLimitReading.Failed(
                UsageLimitState.ApiKey,
                "Codex uses an API key. Usage limits are only available with a ChatGPT sign-in.");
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

    private static IEnumerable<UsageLimitWindow> Windows(CodexRateLimitSnapshot snapshot, bool isMain)
    {
        if (Window(snapshot, snapshot.Primary, "primary", isMain) is { } primary)
        {
            yield return primary;
        }

        if (Window(snapshot, snapshot.Secondary, "secondary", isMain) is { } secondary)
        {
            yield return secondary;
        }

        if (snapshot.IndividualLimit is { RemainingPercent: { } remaining } limit
            && !string.Equals(limit.Limit, Unlimited, StringComparison.OrdinalIgnoreCase))
        {
            yield return new UsageLimitWindow(
                $"{snapshot.LimitId}:spend",
                UsageLimitWindowKind.Other,
                "Spend limit",
                100 - remaining,
                ResetsAt(limit.ResetsAt),
                null);
        }
    }

    private static UsageLimitWindow? Window(CodexRateLimitSnapshot snapshot, CodexRateLimitWindow? window, string slot, bool isMain)
    {
        if (window?.UsedPercent is not { } usedPercent)
        {
            return null;
        }

        var minutes = window.WindowDurationMins is { } duration and > 0 and <= int.MaxValue ? (int)duration : (int?)null;
        var weekly = UsageLimitLabels.IsWeekly(minutes);
        var (kind, label) = isMain
            ? weekly || slot == "secondary"
                ? (UsageLimitWindowKind.Weekly, weekly ? "Weekly" : UsageLimitLabels.Duration(minutes))
                : (UsageLimitWindowKind.Session, UsageLimitLabels.Window(minutes))
            : (weekly ? UsageLimitWindowKind.WeeklyModel : UsageLimitWindowKind.Other,
                $"{snapshot.LimitName ?? snapshot.LimitId} · {UsageLimitLabels.Duration(minutes)}");

        return new UsageLimitWindow($"{snapshot.LimitId}:{slot}", kind, label, usedPercent, ResetsAt(window.ResetsAt), minutes);
    }

    private static DateTimeOffset? ResetsAt(long? seconds) =>
        seconds is { } value and > 0 ? DateTimeOffset.FromUnixTimeSeconds(value) : null;

    private static UsageLimitCredits? Credits(CodexCreditsSnapshot? credits) =>
        credits is null ? null : new UsageLimitCredits(credits.HasCredits ?? false, credits.Unlimited ?? false, credits.Balance);

    private static bool IsLimitReached(CodexRateLimitSnapshot? snapshot) =>
        snapshot?.RateLimitReachedType is { Length: > 0 } || snapshot?.SpendControlReached == true;
}
