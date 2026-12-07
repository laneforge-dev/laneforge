using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Usage;

internal sealed record ClaudeUsageReport
{
    [JsonPropertyName("rate_limits")]
    public ClaudeUsageRateLimits? RateLimits { get; init; }
}
