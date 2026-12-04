using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Permissions;

internal sealed record ClaudePermissionToolInput
{
    [JsonPropertyName("command")]
    public string? Command { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("file_path")]
    public string? FilePath { get; init; }

    [JsonPropertyName("notebook_path")]
    public string? NotebookPath { get; init; }

    [JsonPropertyName("url")]
    public string? Url { get; init; }

    [JsonPropertyName("query")]
    public string? Query { get; init; }

    [JsonPropertyName("plan")]
    public string? Plan { get; init; }

    [JsonPropertyName("questions")]
    public IReadOnlyList<ClaudeQuestion>? Questions { get; init; }
}
