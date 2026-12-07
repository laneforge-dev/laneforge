using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Usage;

internal sealed record ClaudeUsageLimitScope
{
    [JsonPropertyName("model")]
    public ClaudeUsageLimitModel? Model { get; init; }
}
