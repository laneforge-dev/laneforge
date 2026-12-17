using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Transcript;

internal sealed record ClaudeTranscriptCustomTitle : ClaudeTranscriptEntry
{
    [JsonPropertyName("customTitle")]
    public string? CustomTitle { get; init; }
}
