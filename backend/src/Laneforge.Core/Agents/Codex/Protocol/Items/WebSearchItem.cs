using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Items;

internal sealed record WebSearchItem : CodexThreadItem
{
    [JsonPropertyName("query")]
    public string? Query { get; init; }

    [JsonPropertyName("action")]
    public JsonElement Action { get; init; }

    [JsonPropertyName("results")]
    public JsonElement Results { get; init; }
}
