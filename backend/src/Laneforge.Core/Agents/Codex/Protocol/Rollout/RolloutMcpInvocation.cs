using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

internal sealed record RolloutMcpInvocation
{
    [JsonPropertyName("server")]
    public string? Server { get; init; }

    [JsonPropertyName("tool")]
    public string? Tool { get; init; }

    [JsonPropertyName("arguments")]
    public JsonElement Arguments { get; init; }
}
