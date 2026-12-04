using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Items;

internal sealed record FileChangeItem : CodexThreadItem
{
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("changes")]
    public JsonElement Changes { get; init; }
}
