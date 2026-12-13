using Laneforge.Core.Agents.UsageLimits;

namespace Laneforge.Core.Agents.Claude;

internal sealed record ClaudeUsageParseResult(UsageLimitReading Reading, bool ConsumedModelUsage);
