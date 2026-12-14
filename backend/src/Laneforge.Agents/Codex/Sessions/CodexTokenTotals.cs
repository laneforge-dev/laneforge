using Laneforge.Agents.Codex.Protocol.Notifications;

namespace Laneforge.Agents.Codex.Sessions;

internal readonly record struct CodexTokenTotals(long Input, long Cached, long Output, long Reasoning, long Total)
{
    public static CodexTokenTotals From(TokenUsageBreakdown breakdown) => new(
        breakdown.InputTokens ?? 0,
        breakdown.CachedInputTokens ?? 0,
        breakdown.OutputTokens ?? 0,
        breakdown.ReasoningOutputTokens ?? 0,
        (breakdown.InputTokens ?? 0) + (breakdown.OutputTokens ?? 0));
}
