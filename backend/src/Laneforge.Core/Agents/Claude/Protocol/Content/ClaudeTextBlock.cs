using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Claude.Protocol.Content;

internal sealed record ClaudeTextBlock : ClaudeContentBlock
{
    [JsonPropertyName("text")]
    public string? Text { get; init; }
}
