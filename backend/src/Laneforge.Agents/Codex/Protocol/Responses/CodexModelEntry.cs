using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Responses;

internal sealed record CodexModelEntry
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("model")]
    public string? Model { get; init; }

    [JsonPropertyName("displayName")]
    public string? DisplayName { get; init; }

    [JsonPropertyName("hidden")]
    public bool Hidden { get; init; }

    [JsonPropertyName("isDefault")]
    public bool IsDefault { get; init; }

    [JsonPropertyName("defaultReasoningEffort")]
    public string? DefaultReasoningEffort { get; init; }

    [JsonPropertyName("supportedReasoningEfforts")]
    public IReadOnlyList<CodexReasoningEffortOption>? SupportedReasoningEfforts { get; init; }
}
