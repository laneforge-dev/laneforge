using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Rollout;

internal sealed record RolloutTokenCount : RolloutEventMsg
{
    [JsonPropertyName("info")]
    public RolloutTokenInfo? Info { get; init; }
}
