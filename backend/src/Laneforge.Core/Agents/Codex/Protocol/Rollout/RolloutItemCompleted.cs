using System.Text.Json.Serialization;
using Laneforge.Core.Agents.Codex.Protocol.Items;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

internal sealed record RolloutItemCompleted : RolloutEventMsg
{
    [JsonPropertyName("item")]
    public CodexThreadItem? Item { get; init; }
}
