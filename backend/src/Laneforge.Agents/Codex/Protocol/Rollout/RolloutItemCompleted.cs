using System.Text.Json.Serialization;
using Laneforge.Agents.Codex.Protocol.Items;

namespace Laneforge.Agents.Codex.Protocol.Rollout;

internal sealed record RolloutItemCompleted : RolloutEventMsg
{
    [JsonPropertyName("item")]
    public CodexThreadItem? Item { get; init; }
}
