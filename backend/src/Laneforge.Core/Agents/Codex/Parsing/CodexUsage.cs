using Laneforge.Core.Agents.Codex.Protocol.Notifications;

namespace Laneforge.Core.Agents.Codex;

internal static class CodexUsage
{
    public static AgentUsage FromCumulative(
        string? model,
        TokenUsageBreakdown total,
        TokenUsageBreakdown? start,
        long? contextTokens,
        long? contextWindow,
        DateTimeOffset? occurredAt) =>
        Create(
            model,
            Delta(total.InputTokens, start?.InputTokens),
            Delta(total.CachedInputTokens, start?.CachedInputTokens),
            Delta(total.OutputTokens, start?.OutputTokens),
            Delta(total.ReasoningOutputTokens, start?.ReasoningOutputTokens),
            contextTokens,
            contextWindow,
            occurredAt);

    public static AgentUsage Create(
        string? model,
        long input,
        long cachedInput,
        long output,
        long reasoning,
        long? contextTokens,
        long? contextWindow,
        DateTimeOffset? occurredAt)
    {
        var cached = Math.Clamp(cachedInput, 0, Math.Max(0, input));
        return new AgentUsage(
            model,
            Math.Max(0, input - cached),
            cached,
            0,
            Math.Max(0, output),
            Math.Max(0, reasoning),
            ContextTokens: contextTokens,
            ContextWindow: contextWindow,
            OccurredAt: occurredAt);
    }

    private static long Delta(long? end, long? start) => Math.Max(0, (end ?? 0) - (start ?? 0));
}
