using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.RateLimits;

internal sealed record CodexCreditsSnapshot
{
    [JsonPropertyName("hasCredits")]
    public bool? HasCredits { get; init; }

    [JsonPropertyName("unlimited")]
    public bool? Unlimited { get; init; }

    [JsonPropertyName("balance")]
    public string? Balance { get; init; }
}
