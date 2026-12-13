using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Claude.Protocol.Content;

internal sealed record ClaudeFileToolInput
{
    [JsonPropertyName("file_path")]
    public string? FilePath { get; init; }

    [JsonPropertyName("notebook_path")]
    public string? NotebookPath { get; init; }
}
