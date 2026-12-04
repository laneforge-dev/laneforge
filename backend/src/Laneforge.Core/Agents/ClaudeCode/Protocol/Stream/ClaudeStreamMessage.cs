using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Stream;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type", IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(ClaudeSystemMessage), "system")]
[JsonDerivedType(typeof(ClaudeAssistantMessage), "assistant")]
[JsonDerivedType(typeof(ClaudeUserMessage), "user")]
[JsonDerivedType(typeof(ClaudeResultMessage), "result")]
[JsonDerivedType(typeof(ClaudeControlRequestMessage), "control_request")]
[JsonDerivedType(typeof(ClaudeControlCancelMessage), "control_cancel_request")]
internal record ClaudeStreamMessage
{
    [JsonPropertyName("session_id")]
    public string? SessionId { get; init; }
}
