using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Requests;

internal sealed record ClaudeBase64Source(
    [property: JsonPropertyName("media_type")] string MediaType,
    [property: JsonPropertyName("data")] string Data)
{
    [JsonPropertyName("type")]
    [JsonPropertyOrder(-1)]
    public string Type => "base64";
}
