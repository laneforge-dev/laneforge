using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Items;

internal sealed record CommandExecutionItem : CodexThreadItem
{
    [JsonPropertyName("command")]
    public string? Command { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("exitCode")]
    public int? ExitCode { get; init; }

    [JsonPropertyName("aggregatedOutput")]
    public string? AggregatedOutput { get; init; }

    [JsonPropertyName("durationMs")]
    public long? DurationMs { get; init; }

    [JsonPropertyName("commandActions")]
    public JsonElement CommandActions { get; init; }
}
