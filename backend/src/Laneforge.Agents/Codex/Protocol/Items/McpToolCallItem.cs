using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Items;

internal sealed record McpToolCallItem : CodexToolCallItem
{
    [JsonPropertyName("server")]
    public string? Server { get; init; }
}
