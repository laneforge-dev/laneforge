using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Items;

internal sealed record WebSearchItem : CodexThreadItem
{
    [JsonPropertyName("query")]
    public string? Query { get; init; }
}
