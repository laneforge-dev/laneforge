using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Usage;

internal sealed record ClaudeExtraUsage
{
    [JsonPropertyName("is_enabled")]
    public bool? IsEnabled { get; init; }

    [JsonPropertyName("utilization")]
    public double? Utilization { get; init; }
}
