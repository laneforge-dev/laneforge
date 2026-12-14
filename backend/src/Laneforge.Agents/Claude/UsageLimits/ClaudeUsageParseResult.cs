namespace Laneforge.Agents.Claude.UsageLimits;

internal sealed record ClaudeUsageParseResult(UsageLimitReading Reading, bool ConsumedModelUsage);
