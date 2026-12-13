using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Claude.Protocol.Content;

internal sealed record ClaudeToolResultPart
{
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("text")]
    public string? Text { get; init; }

    [JsonPropertyName("source")]
    public ClaudeImageSource? Source { get; init; }
}
