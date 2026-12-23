using System.Text.Json.Serialization;
using Laneforge.Agents.Claude.Protocol.Content;

namespace Laneforge.Agents.Claude.Protocol.Stream;

internal sealed record ClaudeResultMessage : ClaudeStreamMessage
{
    [JsonPropertyName("is_error")]
    public bool? IsError { get; init; }

    [JsonPropertyName("result")]
    public string? Result { get; init; }

    [JsonPropertyName("errors")]
    public IReadOnlyList<string>? Errors { get; init; }

    [JsonPropertyName("total_cost_usd")]
    public double? TotalCostUsd { get; init; }

    [JsonPropertyName("usage")]
    public ClaudeUsage? Usage { get; init; }

    [JsonPropertyName("modelUsage")]
    public IReadOnlyDictionary<string, ClaudeModelUsage>? ModelUsage { get; init; }

    [JsonPropertyName("model_usage_since_last_result")]
    public IReadOnlyDictionary<string, ClaudeModelUsage>? ModelUsageSinceLastResult { get; init; }
}
