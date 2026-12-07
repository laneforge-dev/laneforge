using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

internal record RolloutToolCallOutput : RolloutResponseItem
{
    [JsonPropertyName("call_id")]
    public string? CallId { get; init; }

    [JsonPropertyName("output")]
    public JsonElement Output { get; init; }
}
