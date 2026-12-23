using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Stream;

internal sealed record ClaudeRateLimitInfo
{
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("resetsAt")]
    public long? ResetsAt { get; init; }

    [JsonPropertyName("rateLimitType")]
    public string? RateLimitType { get; init; }

    [JsonPropertyName("utilization")]
    public double? Utilization { get; init; }
}
