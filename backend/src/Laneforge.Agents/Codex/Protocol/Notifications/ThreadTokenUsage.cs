using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Notifications;

internal sealed record ThreadTokenUsage
{
    [JsonPropertyName("total")]
    public TokenUsageBreakdown? Total { get; init; }

    [JsonPropertyName("last")]
    public TokenUsageBreakdown? Last { get; init; }

    [JsonPropertyName("modelContextWindow")]
    public long? ModelContextWindow { get; init; }
}
