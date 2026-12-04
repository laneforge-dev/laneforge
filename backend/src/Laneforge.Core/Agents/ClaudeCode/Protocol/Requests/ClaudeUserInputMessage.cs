using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Requests;

internal sealed record ClaudeUserInputMessage([property: JsonPropertyName("content")] string Content)
{
    [JsonPropertyName("role")]
    [JsonPropertyOrder(-1)]
    public string Role => "user";
}
