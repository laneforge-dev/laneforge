using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Usage;

internal sealed record ClaudeUsageReport
{
    [JsonPropertyName("rate_limits")]
    public ClaudeUsageRateLimits? RateLimits { get; init; }
}
