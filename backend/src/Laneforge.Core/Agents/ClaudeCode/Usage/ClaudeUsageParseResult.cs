using Laneforge.Core.Agents.UsageLimits;

namespace Laneforge.Core.Agents.ClaudeCode;

internal sealed record ClaudeUsageParseResult(UsageLimitReading Reading, bool ConsumedModelUsage);
