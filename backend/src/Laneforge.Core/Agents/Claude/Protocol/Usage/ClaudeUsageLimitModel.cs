using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Claude.Protocol.Usage;

internal sealed record ClaudeUsageLimitModel
{
    [JsonPropertyName("display_name")]
    public string? DisplayName { get; init; }
}
