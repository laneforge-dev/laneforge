using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Requests;

internal sealed record ClaudeControlRequest(
    [property: JsonPropertyName("request_id")] string RequestId,
    [property: JsonPropertyName("request")] ClaudeControlRequestBody Request)
{
    [JsonPropertyName("type")]
    [JsonPropertyOrder(-1)]
    public string Type => "control_request";
}
