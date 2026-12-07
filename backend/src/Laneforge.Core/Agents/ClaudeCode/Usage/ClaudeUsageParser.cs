using System.Globalization;
using System.Text.RegularExpressions;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Stream;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Usage;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Agents.UsageLimits;

namespace Laneforge.Core.Agents.ClaudeCode;

internal static partial class ClaudeUsageParser
{
    private const int SessionMinutes = 300;
    private const int WeekMinutes = 10080;
    private const string SubscriptionKeySource = "none";

    public static ClaudeUsageParseResult Parse(IEnumerable<string> lines)
    {
        string? apiKeySource = null;
        ClaudeUsageReport? report = null;
        ClaudeResultMessage? result = null;

        foreach (var line in lines)
        {
            switch (JsonLine.TryRead(line, ClaudeCodeJsonContext.Default.ClaudeStreamMessage))
            {
                case ClaudeSystemMessage { Subtype: "init" } init:
                    apiKeySource = init.ApiKeySource;
                    break;
                case ClaudeAssistantMessage { UsageReport: { } usageReport }:
                    report = usageReport;
                    break;
                case ClaudeResultMessage resultMessage:
                    result = resultMessage;
                    break;
            }
        }

        if (result is not null && ConsumedModelUsage(result))
        {
            return new ClaudeUsageParseResult(
                UsageLimitReading.Failed(
                    UsageLimitState.Unavailable,
                    "Claude Code reported model usage while reading limits. Laneforge stopped reading Claude limits until it restarts."),
                true);
        }

        return new ClaudeUsageParseResult(Interpret(apiKeySource, report, result), false);
    }

    private static UsageLimitReading Interpret(string? apiKeySource, ClaudeUsageReport? report, ClaudeResultMessage? result)
    {
        if (apiKeySource is { Length: > 0 } && !string.Equals(apiKeySource, SubscriptionKeySource, StringComparison.Ordinal))
        {
            return UsageLimitReading.Failed(
                UsageLimitState.ApiKey,
                "Claude Code uses an API key. Usage limits are only available with a Claude subscription.");
        }

        var windows = report?.RateLimits?.Limits is { Count: > 0 } limits
            ? [.. limits.Select(Window).OfType<UsageLimitWindow>(), .. ExtraUsage(report.RateLimits.ExtraUsage)]
            : TextWindows(result?.Result);

        if (windows.Count > 0)
        {
            return new UsageLimitReading(
                UsageLimitState.Available,
                null,
                windows,
                null,
                windows.Any(window => window.UsedPercent >= 100),
                null);
        }

        var text = result?.Result ?? string.Empty;
        if (result is null)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, "Claude Code did not answer the usage request.");
        }

        if (text.Contains("not logged in", StringComparison.OrdinalIgnoreCase)
            || text.Contains("/login", StringComparison.OrdinalIgnoreCase)
            || text.Contains("please log in", StringComparison.OrdinalIgnoreCase))
        {
            return UsageLimitReading.Failed(UsageLimitState.SignedOut, "Sign in to Claude Code to see usage limits.");
        }

        if (text.Contains("rate limit", StringComparison.OrdinalIgnoreCase))
        {
            return UsageLimitReading.Failed(UsageLimitState.RateLimited, "Claude Code is rate limiting usage requests. Laneforge retries later.");
        }

        return result.IsError == true
            ? UsageLimitReading.Failed(UsageLimitState.Unavailable, "Claude Code could not read usage limits.")
            : UsageLimitReading.Failed(UsageLimitState.Unsupported, "Claude Code did not report subscription limits for this account.");
    }

    private static bool ConsumedModelUsage(ClaudeResultMessage result) =>
        result.TotalCostUsd > 0
        || result.Usage is { } usage
        && (usage.InputTokens > 0 || usage.OutputTokens > 0 || usage.CacheCreationInputTokens > 0 || usage.CacheReadInputTokens > 0)
        || result.ModelUsage is { Count: > 0 };

    private static UsageLimitWindow? Window(ClaudeUsageLimit limit)
    {
        if (limit.Percent is not { } percent || limit.Kind is not { Length: > 0 } kind)
        {
            return null;
        }

        var resetsAt = DateTimeOffset.TryParse(limit.ResetsAt, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : (DateTimeOffset?)null;
        var model = limit.Scope?.Model?.DisplayName ?? limit.Group ?? "Scoped";

        return kind switch
        {
            "session" => new UsageLimitWindow("claude:session", UsageLimitWindowKind.Session, "5-hour window", percent, resetsAt, SessionMinutes),
            "weekly_all" => new UsageLimitWindow("claude:weekly", UsageLimitWindowKind.Weekly, "Weekly", percent, resetsAt, WeekMinutes),
            "weekly_scoped" => new UsageLimitWindow(
                $"claude:weekly:{model}", UsageLimitWindowKind.WeeklyModel, $"Weekly · {model}", percent, resetsAt, WeekMinutes),
            _ => new UsageLimitWindow($"claude:{kind}", UsageLimitWindowKind.Other, limit.Group ?? kind, percent, resetsAt, null)
        };
    }

    private static IEnumerable<UsageLimitWindow> ExtraUsage(ClaudeExtraUsage? extraUsage)
    {
        if (extraUsage is { IsEnabled: true, Utilization: { } utilization })
        {
            yield return new UsageLimitWindow("claude:extra", UsageLimitWindowKind.Other, "Extra usage", utilization, null, null);
        }
    }

    private static List<UsageLimitWindow> TextWindows(string? text)
    {
        List<UsageLimitWindow> windows = [];
        if (string.IsNullOrEmpty(text))
        {
            return windows;
        }

        foreach (Match match in UsageLine().Matches(text))
        {
            var percent = double.Parse(match.Groups["percent"].Value, CultureInfo.InvariantCulture);
            var scope = match.Groups["scope"].Value;
            windows.Add(match.Groups["name"].Value == "session"
                ? new UsageLimitWindow("claude:session", UsageLimitWindowKind.Session, "5-hour window", percent, null, SessionMinutes)
                : scope == "all models"
                    ? new UsageLimitWindow("claude:weekly", UsageLimitWindowKind.Weekly, "Weekly", percent, null, WeekMinutes)
                    : new UsageLimitWindow(
                        $"claude:weekly:{scope}", UsageLimitWindowKind.WeeklyModel, $"Weekly · {scope}", percent, null, WeekMinutes));
        }

        return windows;
    }

    [GeneratedRegex(@"^Current (?<name>session|week)(?: \((?<scope>[^)]+)\))?:\s*(?<percent>\d+(?:\.\d+)?)% used", RegexOptions.Multiline)]
    private static partial Regex UsageLine();
}
