using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type", IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(CodexRolloutSessionMeta), "session_meta")]
[JsonDerivedType(typeof(CodexRolloutTurnContext), "turn_context")]
[JsonDerivedType(typeof(CodexRolloutResponseItem), "response_item")]
[JsonDerivedType(typeof(CodexRolloutEventMsg), "event_msg")]
internal record CodexRolloutLine
{
    [JsonPropertyName("timestamp")]
    public string? Timestamp { get; init; }
}
