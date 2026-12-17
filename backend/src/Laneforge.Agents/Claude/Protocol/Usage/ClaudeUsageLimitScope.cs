using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Usage;

internal sealed record ClaudeUsageLimitScope
{
    [JsonPropertyName("model")]
    public ClaudeUsageLimitModel? Model { get; init; }
}
