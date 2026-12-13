using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Claude.Protocol.Transcript;

internal sealed record ClaudeTranscriptCostState : ClaudeTranscriptEntry
{
    [JsonPropertyName("totalCostUSD")]
    public double? TotalCostUsd { get; init; }
}
