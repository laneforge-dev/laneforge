using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Stream;

internal sealed record ClaudeSystemMessage : ClaudeStreamMessage
{
    [JsonPropertyName("subtype")]
    public string? Subtype { get; init; }

    [JsonPropertyName("apiKeySource")]
    public string? ApiKeySource { get; init; }

    [JsonPropertyName("cwd")]
    public string? Cwd { get; init; }

    [JsonPropertyName("model")]
    public string? Model { get; init; }

    [JsonPropertyName("attempt")]
    public int? Attempt { get; init; }

    [JsonPropertyName("max_retries")]
    public int? MaxRetries { get; init; }

    [JsonPropertyName("error_status")]
    public int? ErrorStatus { get; init; }

    [JsonPropertyName("error")]
    public JsonElement Error { get; init; }
}
