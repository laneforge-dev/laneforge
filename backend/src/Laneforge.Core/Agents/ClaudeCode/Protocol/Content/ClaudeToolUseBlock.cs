using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Content;

internal sealed record ClaudeToolUseBlock : ClaudeContentBlock
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("input")]
    public JsonElement Input { get; init; }
}
