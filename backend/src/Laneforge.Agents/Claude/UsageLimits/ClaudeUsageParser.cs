using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Laneforge.Agents.Claude.Parsing;
using Laneforge.Agents.Claude.Protocol.Stream;
using Laneforge.Agents.Claude.Protocol.Usage;
using Laneforge.Agents.Common.UsageLimits;

namespace Laneforge.Agents.Claude.UsageLimits;

internal static partial class ClaudeUsageParser
{
    public const int SessionMinutes = 300;
    public const int WeekMinutes = 10080;
    public const string SessionId = "claude:session";
    public const string WeeklyId = "claude:weekly";
    private const string SubscriptionKeySource = "none";

    public static string ModelWeeklyId(string model) => $"claude:weekly:{model}";

    public static ClaudeUsageParseResult Parse(string output)
    {
        string? apiKeySource = null;
        ClaudeUsageReport? report = null;
        ClaudeResultMessage? result = null;
        var bytes = Encoding.UTF8.GetBytes(output);
        foreach (var range in bytes.AsSpan().Split((byte)'\n'))
        {
            if (!JsonLine.TryRead(bytes.AsSpan()[range], ClaudeJsonContext.Default.ClaudeStreamMessage, out var message))
            {
                continue;
            }

            switch (message)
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
                    UsageLimitTexts.Stopped(ClaudeAgent.DisplayName)),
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
                UsageLimitTexts.ApiKey(ClaudeAgent.DisplayName, "Claude"));
        }

        var windows = report?.RateLimits?.Limits is { Count: > 0 } limits
            ? ReportWindows(limits, report.RateLimits.ExtraUsage)
            : TextWindows(result?.Result);
        if (windows.Count > 0)
        {
            var reached = false;
            foreach (var window in windows)
            {
                reached |= window.UsedPercent >= 100;
            }

            return new UsageLimitReading(UsageLimitState.Available, null, windows, null, reached, null);
        }

        if (result is null)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, UsageLimitTexts.NoAnswer(ClaudeAgent.DisplayName));
        }

        var text = result.Result ?? string.Empty;
        if (text.Contains("not logged in", StringComparison.OrdinalIgnoreCase)
            || text.Contains("/login", StringComparison.OrdinalIgnoreCase)
            || text.Contains("please log in", StringComparison.OrdinalIgnoreCase))
        {
            return UsageLimitReading.Failed(UsageLimitState.SignedOut, UsageLimitTexts.SignedOut(ClaudeAgent.DisplayName));
        }

        if (LimitReachedLine().IsMatch(text))
        {
            return new UsageLimitReading(UsageLimitState.Available, null, [], null, true, null);
        }

        if (text.Contains("rate limit", StringComparison.OrdinalIgnoreCase))
        {
            return UsageLimitReading.Failed(UsageLimitState.RateLimited, UsageLimitTexts.RateLimited(ClaudeAgent.DisplayName));
        }

        return result.IsError == true
            ? UsageLimitReading.Failed(UsageLimitState.Unavailable, UsageLimitTexts.ReadFailed(ClaudeAgent.DisplayName))
            : UsageLimitReading.Failed(UsageLimitState.Unsupported, UsageLimitTexts.Unsupported(ClaudeAgent.DisplayName));
    }

    private static List<UsageLimitWindow> ReportWindows(IReadOnlyList<ClaudeUsageLimit> limits, ClaudeExtraUsage? extraUsage)
    {
        var windows = new List<UsageLimitWindow>(limits.Count + 1);
        foreach (var limit in limits)
        {
            if (Window(limit) is { } window)
            {
                windows.Add(window);
            }
        }

        if (extraUsage is { IsEnabled: true, Utilization: { } utilization })
        {
            windows.Add(new UsageLimitWindow("claude:extra", UsageLimitWindowKind.ExtraUsage, null, utilization, null, null));
        }

        return windows;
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
        var model = limit.Scope?.Model?.DisplayName ?? limit.Group;
        return kind switch
        {
            "session" => new UsageLimitWindow(SessionId, UsageLimitWindowKind.Session, null, percent, resetsAt, SessionMinutes),
            "weekly_all" => new UsageLimitWindow(WeeklyId, UsageLimitWindowKind.Weekly, null, percent, resetsAt, WeekMinutes),
            "weekly_scoped" => new UsageLimitWindow(
                ModelWeeklyId(model ?? "scoped"), UsageLimitWindowKind.WeeklyModel, model, percent, resetsAt, WeekMinutes),
            _ => new UsageLimitWindow($"claude:{kind}", UsageLimitWindowKind.Other, limit.Group ?? kind, percent, resetsAt, null)
        };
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
                ? new UsageLimitWindow(SessionId, UsageLimitWindowKind.Session, null, percent, null, SessionMinutes)
                : scope == "all models"
                    ? new UsageLimitWindow(WeeklyId, UsageLimitWindowKind.Weekly, null, percent, null, WeekMinutes)
                    : new UsageLimitWindow(
                        ModelWeeklyId(scope), UsageLimitWindowKind.WeeklyModel, scope, percent, null, WeekMinutes));
        }

        return windows;
    }

    [GeneratedRegex(@"usage limit reached|hit your (?:\w+ )?limit", RegexOptions.IgnoreCase)]
    private static partial Regex LimitReachedLine();

    [GeneratedRegex(@"^Current (?<name>session|week)(?: \((?<scope>[^)]+)\))?:\s*(?<percent>\d+(?:\.\d+)?)% used", RegexOptions.Multiline)]
    private static partial Regex UsageLine();
}
