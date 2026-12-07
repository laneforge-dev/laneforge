using System.Text.Json.Serialization;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Content;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Stream;

internal sealed record ClaudeResultMessage : ClaudeStreamMessage
{
    [JsonPropertyName("is_error")]
    public bool? IsError { get; init; }

    [JsonPropertyName("result")]
    public string? Result { get; init; }

    [JsonPropertyName("queued_turn_count")]
    public int? QueuedTurnCount { get; init; }

    [JsonPropertyName("total_cost_usd")]
    public double? TotalCostUsd { get; init; }

    [JsonPropertyName("usage")]
    public ClaudeUsage? Usage { get; init; }

    [JsonPropertyName("modelUsage")]
    public IReadOnlyDictionary<string, ClaudeModelUsage>? ModelUsage { get; init; }
}
