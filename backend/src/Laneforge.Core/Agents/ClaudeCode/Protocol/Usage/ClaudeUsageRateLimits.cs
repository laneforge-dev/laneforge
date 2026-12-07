using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Usage;

internal sealed record ClaudeUsageRateLimits
{
    [JsonPropertyName("limits")]
    public IReadOnlyList<ClaudeUsageLimit>? Limits { get; init; }

    [JsonPropertyName("extra_usage")]
    public ClaudeExtraUsage? ExtraUsage { get; init; }
}
