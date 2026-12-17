using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Items;

internal sealed record FileChangeKind
{
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("move_path")]
    public string? MovePath { get; init; }
}
