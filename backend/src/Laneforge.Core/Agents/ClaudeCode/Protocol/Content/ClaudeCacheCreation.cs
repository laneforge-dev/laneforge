using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Content;

internal sealed record ClaudeCacheCreation
{
    [JsonPropertyName("ephemeral_1h_input_tokens")]
    public long? OneHourInputTokens { get; init; }
}
