using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Items;

internal sealed record FileChange
{
    [JsonPropertyName("path")]
    public string? Path { get; init; }

    [JsonPropertyName("kind")]
    public FileChangeKind? Kind { get; init; }
}
