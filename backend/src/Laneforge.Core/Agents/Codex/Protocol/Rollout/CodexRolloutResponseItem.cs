using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

internal sealed record CodexRolloutResponseItem : CodexRolloutLine
{
    [JsonPropertyName("payload")]
    public RolloutResponseItem? Payload { get; init; }
}
