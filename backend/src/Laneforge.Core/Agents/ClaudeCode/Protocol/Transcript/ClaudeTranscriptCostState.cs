using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Transcript;

internal sealed record ClaudeTranscriptCostState : ClaudeTranscriptEntry
{
    [JsonPropertyName("totalCostUSD")]
    public double? TotalCostUsd { get; init; }
}
