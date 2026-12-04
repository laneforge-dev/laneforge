using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Content;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Stream;

internal sealed record ClaudeAssistantMessage : ClaudeStreamMessage
{
    [JsonPropertyName("message")]
    public ClaudeApiMessage? Message { get; init; }

    [JsonPropertyName("error")]
    public JsonElement Error { get; init; }

    [JsonIgnore]
    public bool IsApiError => Error.ValueKind == JsonValueKind.String;
}
