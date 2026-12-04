using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Transcript;

internal sealed record ClaudeTranscriptAgentName : ClaudeTranscriptEntry
{
    [JsonPropertyName("agentName")]
    public string? AgentName { get; init; }
}
