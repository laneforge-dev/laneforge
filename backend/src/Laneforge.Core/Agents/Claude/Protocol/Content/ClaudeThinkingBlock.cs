using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Claude.Protocol.Content;

internal sealed record ClaudeThinkingBlock : ClaudeContentBlock
{
    [JsonPropertyName("thinking")]
    public string? Thinking { get; init; }
}
