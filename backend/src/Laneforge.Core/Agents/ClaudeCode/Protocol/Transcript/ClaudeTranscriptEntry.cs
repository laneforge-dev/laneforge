using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Transcript;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type", IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(ClaudeTranscriptUser), "user")]
[JsonDerivedType(typeof(ClaudeTranscriptAssistant), "assistant")]
[JsonDerivedType(typeof(ClaudeTranscriptCostState), "cost-state")]
[JsonDerivedType(typeof(ClaudeTranscriptCustomTitle), "custom-title")]
[JsonDerivedType(typeof(ClaudeTranscriptAgentName), "agent-name")]
internal record ClaudeTranscriptEntry
{
    [JsonPropertyName("sessionId")]
    public string? SessionId { get; init; }

    [JsonPropertyName("cwd")]
    public string? Cwd { get; init; }

    [JsonPropertyName("gitBranch")]
    public string? GitBranch { get; init; }

    [JsonPropertyName("isSidechain")]
    public bool? IsSidechain { get; init; }

    [JsonPropertyName("isMeta")]
    public bool? IsMeta { get; init; }

    [JsonPropertyName("timestamp")]
    public string? Timestamp { get; init; }
}
