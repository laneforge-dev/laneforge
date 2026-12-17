using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Requests;

internal sealed record ClaudeControlResponse([property: JsonPropertyName("response")] ClaudeControlResponseBody Response)
{
    [JsonPropertyName("type")]
    [JsonPropertyOrder(-1)]
    public string Type => "control_response";
}
