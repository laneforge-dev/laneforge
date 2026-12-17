using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Rollout;

internal sealed record RolloutMessageItem : RolloutResponseItem
{
    [JsonPropertyName("role")]
    public string? Role { get; init; }

    [JsonPropertyName("content")]
    public IReadOnlyList<RolloutContentPart>? Content { get; init; }
}
