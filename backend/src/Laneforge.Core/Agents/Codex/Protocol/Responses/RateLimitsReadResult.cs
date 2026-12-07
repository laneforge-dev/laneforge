using System.Text.Json.Serialization;
using Laneforge.Core.Agents.Codex.Protocol.RateLimits;

namespace Laneforge.Core.Agents.Codex.Protocol.Responses;

internal sealed record RateLimitsReadResult
{
    [JsonPropertyName("rateLimits")]
    public CodexRateLimitSnapshot? RateLimits { get; init; }

    [JsonPropertyName("rateLimitsByLimitId")]
    public IReadOnlyDictionary<string, CodexRateLimitSnapshot>? RateLimitsByLimitId { get; init; }

    [JsonPropertyName("ordinaryUsageAllowed")]
    public bool? OrdinaryUsageAllowed { get; init; }
}
