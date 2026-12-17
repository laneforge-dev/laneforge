using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Rollout;

internal sealed record RolloutGitInfo
{
    [JsonPropertyName("branch")]
    public string? Branch { get; init; }
}
