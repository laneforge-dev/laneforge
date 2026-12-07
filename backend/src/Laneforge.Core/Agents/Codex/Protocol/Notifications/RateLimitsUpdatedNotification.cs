using System.Text.Json.Serialization;
using Laneforge.Core.Agents.Codex.Protocol.RateLimits;

namespace Laneforge.Core.Agents.Codex.Protocol.Notifications;

internal sealed record RateLimitsUpdatedNotification
{
    [JsonPropertyName("rateLimits")]
    public CodexRateLimitSnapshot? RateLimits { get; init; }
}
