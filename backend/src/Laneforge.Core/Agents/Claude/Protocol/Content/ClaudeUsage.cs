using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Claude.Protocol.Content;

internal sealed record ClaudeUsage
{
    [JsonPropertyName("input_tokens")]
    public long? InputTokens { get; init; }

    [JsonPropertyName("output_tokens")]
    public long? OutputTokens { get; init; }

    [JsonPropertyName("cache_creation_input_tokens")]
    public long? CacheCreationInputTokens { get; init; }

    [JsonPropertyName("cache_read_input_tokens")]
    public long? CacheReadInputTokens { get; init; }

    [JsonPropertyName("cache_creation")]
    public ClaudeCacheCreation? CacheCreation { get; init; }
}
