using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Usage;

internal sealed record ClaudeUsageLimitModel
{
    [JsonPropertyName("display_name")]
    public string? DisplayName { get; init; }
}
