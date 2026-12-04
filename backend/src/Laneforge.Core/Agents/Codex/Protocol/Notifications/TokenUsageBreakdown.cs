using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Notifications;

internal sealed record TokenUsageBreakdown
{
    [JsonPropertyName("inputTokens")]
    public long? InputTokens { get; init; }

    [JsonPropertyName("cachedInputTokens")]
    public long? CachedInputTokens { get; init; }

    [JsonPropertyName("outputTokens")]
    public long? OutputTokens { get; init; }

    [JsonPropertyName("reasoningOutputTokens")]
    public long? ReasoningOutputTokens { get; init; }
}
