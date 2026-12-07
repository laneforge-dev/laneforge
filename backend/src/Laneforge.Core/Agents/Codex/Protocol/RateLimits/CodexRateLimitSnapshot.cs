using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.RateLimits;

internal sealed record CodexRateLimitSnapshot
{
    [JsonPropertyName("limitId")]
    public string? LimitId { get; init; }

    [JsonPropertyName("limitName")]
    public string? LimitName { get; init; }

    [JsonPropertyName("primary")]
    public CodexRateLimitWindow? Primary { get; init; }

    [JsonPropertyName("secondary")]
    public CodexRateLimitWindow? Secondary { get; init; }

    [JsonPropertyName("credits")]
    public CodexCreditsSnapshot? Credits { get; init; }

    [JsonPropertyName("individualLimit")]
    public CodexSpendControlLimit? IndividualLimit { get; init; }

    [JsonPropertyName("planType")]
    public string? PlanType { get; init; }

    [JsonPropertyName("rateLimitReachedType")]
    public string? RateLimitReachedType { get; init; }

    [JsonPropertyName("spendControlReached")]
    public bool? SpendControlReached { get; init; }
}
