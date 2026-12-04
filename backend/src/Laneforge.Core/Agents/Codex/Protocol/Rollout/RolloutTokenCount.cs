using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

internal sealed record RolloutTokenCount : RolloutEventMsg
{
    [JsonPropertyName("info")]
    public RolloutTokenInfo? Info { get; init; }
}
