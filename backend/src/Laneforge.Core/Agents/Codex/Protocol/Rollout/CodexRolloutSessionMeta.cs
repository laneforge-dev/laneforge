using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

internal sealed record CodexRolloutSessionMeta : CodexRolloutLine
{
    [JsonPropertyName("payload")]
    public RolloutSessionMeta? Payload { get; init; }
}
