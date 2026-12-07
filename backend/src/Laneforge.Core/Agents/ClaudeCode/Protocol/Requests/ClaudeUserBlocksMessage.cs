using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Requests;

internal sealed record ClaudeUserBlocksMessage([property: JsonPropertyName("content")] IReadOnlyList<ClaudeInputBlock> Content)
{
    [JsonPropertyName("role")]
    [JsonPropertyOrder(-1)]
    public string Role => "user";
}
