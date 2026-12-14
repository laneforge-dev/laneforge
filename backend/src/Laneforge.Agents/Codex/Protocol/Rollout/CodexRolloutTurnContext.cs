using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Rollout;

internal sealed record CodexRolloutTurnContext : CodexRolloutLine
{
    [JsonPropertyName("payload")]
    public RolloutTurnContext? Payload { get; init; }
}
