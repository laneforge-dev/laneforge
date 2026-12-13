using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Claude.Protocol.Content;

internal sealed record ClaudeModelUsage
{
    [JsonPropertyName("costUSD")]
    public double? CostUsd { get; init; }

    [JsonPropertyName("contextWindow")]
    public long? ContextWindow { get; init; }
}
