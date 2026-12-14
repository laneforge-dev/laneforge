using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Rollout;

internal sealed record CodexRolloutSessionMeta : CodexRolloutLine
{
    [JsonPropertyName("payload")]
    public RolloutSessionMeta? Payload { get; init; }
}
