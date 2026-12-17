using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Items;

internal sealed record ImageViewItem : CodexThreadItem
{
    [JsonPropertyName("path")]
    public string? Path { get; init; }
}
