using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

internal sealed record RolloutWebSearchEnd : RolloutEventMsg
{
    [JsonPropertyName("call_id")]
    public string? CallId { get; init; }

    [JsonPropertyName("query")]
    public string? Query { get; init; }

    [JsonPropertyName("action")]
    public JsonElement Action { get; init; }

    [JsonPropertyName("results")]
    public JsonElement Results { get; init; }
}
