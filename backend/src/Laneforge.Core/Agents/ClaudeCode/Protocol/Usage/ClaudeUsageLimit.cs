using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Usage;

internal sealed record ClaudeUsageLimit
{
    [JsonPropertyName("kind")]
    public string? Kind { get; init; }

    [JsonPropertyName("group")]
    public string? Group { get; init; }

    [JsonPropertyName("percent")]
    public double? Percent { get; init; }

    [JsonPropertyName("resets_at")]
    public string? ResetsAt { get; init; }

    [JsonPropertyName("scope")]
    public ClaudeUsageLimitScope? Scope { get; init; }
}
