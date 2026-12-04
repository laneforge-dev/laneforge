using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Permissions;

internal sealed record ClaudeQuestion
{
    [JsonPropertyName("question")]
    public string? Question { get; init; }

    [JsonPropertyName("header")]
    public string? Header { get; init; }

    [JsonPropertyName("multiSelect")]
    public bool? MultiSelect { get; init; }

    [JsonPropertyName("options")]
    public IReadOnlyList<ClaudeQuestionOption>? Options { get; init; }
}
