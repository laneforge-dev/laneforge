using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

internal sealed record RolloutTokenInfo
{
    [JsonPropertyName("total_token_usage")]
    public RolloutTokenUsage? Total { get; init; }

    [JsonPropertyName("last_token_usage")]
    public RolloutTokenUsage? Last { get; init; }

    [JsonPropertyName("model_context_window")]
    public long? ModelContextWindow { get; init; }
}
