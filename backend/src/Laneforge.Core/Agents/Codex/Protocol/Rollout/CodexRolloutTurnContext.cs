using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

internal sealed record CodexRolloutTurnContext : CodexRolloutLine
{
    [JsonPropertyName("payload")]
    public RolloutTurnContext? Payload { get; init; }
}
