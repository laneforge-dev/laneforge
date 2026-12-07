using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

internal sealed record RolloutDuration
{
    [JsonPropertyName("secs")]
    public long? Secs { get; init; }

    [JsonPropertyName("nanos")]
    public long? Nanos { get; init; }
}
