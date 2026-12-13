using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Claude.Protocol.Requests;

internal sealed record ClaudeUserInput([property: JsonPropertyName("message")] ClaudeUserInputMessage Message)
{
    [JsonPropertyName("type")]
    [JsonPropertyOrder(-1)]
    public string Type => "user";
}
