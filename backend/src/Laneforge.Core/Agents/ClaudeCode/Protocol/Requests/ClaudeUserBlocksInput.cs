using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Requests;

internal sealed record ClaudeUserBlocksInput([property: JsonPropertyName("message")] ClaudeUserBlocksMessage Message)
{
    [JsonPropertyName("type")]
    [JsonPropertyOrder(-1)]
    public string Type => "user";
}
