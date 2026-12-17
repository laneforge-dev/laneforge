using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Transcript;

internal sealed record ClaudeTranscriptCostState : ClaudeTranscriptEntry
{
    [JsonPropertyName("totalCostUSD")]
    public double? TotalCostUsd { get; init; }
}
