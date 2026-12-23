using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Responses;

internal sealed record CodexReasoningEffortOption
{
    [JsonPropertyName("reasoningEffort")]
    public string? ReasoningEffort { get; init; }
}
