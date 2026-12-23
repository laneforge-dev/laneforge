using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Permissions;

internal sealed record ClaudeQuestionOption
{
    [JsonPropertyName("label")]
    public string? Label { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }
}
