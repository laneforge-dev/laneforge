using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Transcript;

internal sealed record ClaudeTranscriptAgentName : ClaudeTranscriptEntry
{
    [JsonPropertyName("agentName")]
    public string? AgentName { get; init; }
}
