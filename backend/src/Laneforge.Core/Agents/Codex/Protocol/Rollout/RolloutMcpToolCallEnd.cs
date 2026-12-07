using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

internal sealed record RolloutMcpToolCallEnd : RolloutEventMsg
{
    [JsonPropertyName("call_id")]
    public string? CallId { get; init; }

    [JsonPropertyName("invocation")]
    public RolloutMcpInvocation? Invocation { get; init; }

    [JsonPropertyName("duration")]
    public RolloutDuration? Duration { get; init; }

    [JsonPropertyName("result")]
    public JsonElement Result { get; init; }
}
