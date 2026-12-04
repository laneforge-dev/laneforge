using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Requests;

internal sealed record ClaudeControlResponseBody(
    [property: JsonPropertyName("request_id")] string RequestId,
    [property: JsonPropertyName("response")] ClaudePermissionResult Response)
{
    [JsonPropertyName("subtype")]
    [JsonPropertyOrder(-1)]
    public string Subtype => "success";
}
