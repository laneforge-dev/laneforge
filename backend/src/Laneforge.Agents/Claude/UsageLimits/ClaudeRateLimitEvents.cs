using Laneforge.Agents.Claude.Protocol.Stream;

namespace Laneforge.Agents.Claude.UsageLimits;

internal static class ClaudeRateLimitEvents
{
    private const string Rejected = "rejected";

    public static UsageLimitReading? Reading(ClaudeRateLimitInfo? info)
    {
        if (info is null)
        {
            return null;
        }

        var reached = string.Equals(info.Status, Rejected, StringComparison.Ordinal);
        var window = info.Utilization is { } utilization ? Window(info.RateLimitType, utilization * 100, ResetsAt(info.ResetsAt)) : null;
        if (window is null && !reached)
        {
            return null;
        }

        return new UsageLimitReading(UsageLimitState.Available, null, window is null ? [] : [window], null, reached, null);
    }

    private static UsageLimitWindow? Window(string? type, double percent, DateTimeOffset? resetsAt) => type switch
    {
        "five_hour" => new UsageLimitWindow(ClaudeUsageParser.SessionId, UsageLimitWindowKind.Session, null, percent, resetsAt, ClaudeUsageParser.SessionMinutes),
        "seven_day" => new UsageLimitWindow(ClaudeUsageParser.WeeklyId, UsageLimitWindowKind.Weekly, null, percent, resetsAt, ClaudeUsageParser.WeekMinutes),
        "seven_day_opus" => ModelWindow("Opus", percent, resetsAt),
        "seven_day_sonnet" => ModelWindow("Sonnet", percent, resetsAt),
        _ => null
    };

    private static UsageLimitWindow ModelWindow(string model, double percent, DateTimeOffset? resetsAt) =>
        new(ClaudeUsageParser.ModelWeeklyId(model), UsageLimitWindowKind.WeeklyModel, model, percent, resetsAt, ClaudeUsageParser.WeekMinutes);

    private static DateTimeOffset? ResetsAt(long? seconds) =>
        seconds is { } value and > 0 ? DateTimeOffset.FromUnixTimeSeconds(value) : null;
}
