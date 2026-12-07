using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.RateLimits;

internal sealed record CodexRateLimitWindow
{
    [JsonPropertyName("usedPercent")]
    public double? UsedPercent { get; init; }

    [JsonPropertyName("windowDurationMins")]
    public long? WindowDurationMins { get; init; }

    [JsonPropertyName("resetsAt")]
    public long? ResetsAt { get; init; }
}
