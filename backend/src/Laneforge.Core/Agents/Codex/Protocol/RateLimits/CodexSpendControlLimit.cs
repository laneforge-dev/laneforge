using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.RateLimits;

internal sealed record CodexSpendControlLimit
{
    [JsonPropertyName("limit")]
    public string? Limit { get; init; }

    [JsonPropertyName("remainingPercent")]
    public double? RemainingPercent { get; init; }

    [JsonPropertyName("resetsAt")]
    public long? ResetsAt { get; init; }
}
