using Laneforge.Agents.Codex.Sessions;

namespace Laneforge.Agents.Codex.Parsing;

internal static class CodexUsage
{
    public static readonly AgentCost NoCost = new(null, null, AgentCostSource.Reported);

    public static AgentUsage FromCumulative(string? model, CodexTokenTotals total, CodexTokenTotals start, long? contextTokens, long? contextWindow, DateTimeOffset? occurredAt) =>
        Create(
            model,
            Math.Max(0, total.Input - start.Input),
            Math.Max(0, total.Cached - start.Cached),
            Math.Max(0, total.Output - start.Output),
            Math.Max(0, total.Reasoning - start.Reasoning),
            contextTokens,
            contextWindow,
            occurredAt);

    public static AgentUsage Create(string? model, long input, long cachedInput, long output, long reasoning, long? contextTokens, long? contextWindow, DateTimeOffset? occurredAt)
    {
        var cached = Math.Clamp(cachedInput, 0, Math.Max(0, input));
        return new AgentUsage(
            model,
            Math.Max(0, input - cached),
            cached,
            0,
            Math.Max(0, output),
            Math.Max(0, reasoning),
            0,
            contextTokens,
            contextWindow,
            null,
            occurredAt,
            null);
    }
}
