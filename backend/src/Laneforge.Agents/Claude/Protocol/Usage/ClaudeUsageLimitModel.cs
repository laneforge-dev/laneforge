using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Usage;

internal sealed record ClaudeUsageLimitModel
{
    [JsonPropertyName("display_name")]
    public string? DisplayName { get; init; }
}
