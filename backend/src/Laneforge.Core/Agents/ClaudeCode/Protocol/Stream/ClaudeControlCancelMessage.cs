using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Stream;

internal sealed record ClaudeControlCancelMessage : ClaudeStreamMessage
{
    [JsonPropertyName("request_id")]
    public string? RequestId { get; init; }
}
