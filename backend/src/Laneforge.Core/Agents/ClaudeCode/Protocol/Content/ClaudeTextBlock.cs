using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Content;

internal sealed record ClaudeTextBlock : ClaudeContentBlock
{
    [JsonPropertyName("text")]
    public string? Text { get; init; }
}
