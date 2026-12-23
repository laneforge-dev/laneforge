using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Stream;

internal sealed record ClaudeRateLimitEventMessage : ClaudeStreamMessage
{
    [JsonPropertyName("rate_limit_info")]
    public ClaudeRateLimitInfo? RateLimitInfo { get; init; }
}
