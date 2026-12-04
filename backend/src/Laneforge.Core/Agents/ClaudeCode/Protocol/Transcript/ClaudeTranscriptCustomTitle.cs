using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Transcript;

internal sealed record ClaudeTranscriptCustomTitle : ClaudeTranscriptEntry
{
    [JsonPropertyName("customTitle")]
    public string? CustomTitle { get; init; }
}
