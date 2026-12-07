using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Items;

internal abstract record CodexToolCallItem : CodexThreadItem
{
    [JsonPropertyName("tool")]
    public string? Tool { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("arguments")]
    public JsonElement Arguments { get; init; }

    [JsonPropertyName("result")]
    public JsonElement Result { get; init; }

    [JsonPropertyName("contentItems")]
    public JsonElement ContentItems { get; init; }

    [JsonPropertyName("error")]
    public JsonElement Error { get; init; }

    [JsonPropertyName("durationMs")]
    public long? DurationMs { get; init; }
}
