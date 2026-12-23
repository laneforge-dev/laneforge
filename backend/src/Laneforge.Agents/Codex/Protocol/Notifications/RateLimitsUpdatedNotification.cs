using System.Text.Json.Serialization;
using Laneforge.Agents.Codex.Protocol.RateLimits;

namespace Laneforge.Agents.Codex.Protocol.Notifications;

internal sealed record RateLimitsUpdatedNotification
{
    [JsonPropertyName("rateLimits")]
    public CodexRateLimitSnapshot? RateLimits { get; init; }
}
