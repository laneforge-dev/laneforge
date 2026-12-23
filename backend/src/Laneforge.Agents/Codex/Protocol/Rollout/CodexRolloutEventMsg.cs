using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Rollout;

internal sealed record CodexRolloutEventMsg : CodexRolloutLine
{
    [JsonPropertyName("payload")]
    public RolloutEventMsg? Payload { get; init; }
}
