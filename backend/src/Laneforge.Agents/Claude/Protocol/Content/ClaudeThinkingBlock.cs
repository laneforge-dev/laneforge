using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Content;

internal sealed record ClaudeThinkingBlock : ClaudeContentBlock
{
    [JsonPropertyName("thinking")]
    public string? Thinking { get; init; }
}
