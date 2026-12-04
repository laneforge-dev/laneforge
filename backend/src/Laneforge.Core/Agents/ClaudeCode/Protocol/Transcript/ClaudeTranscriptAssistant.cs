using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Content;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Transcript;

internal sealed record ClaudeTranscriptAssistant : ClaudeTranscriptEntry
{
    [JsonPropertyName("message")]
    public ClaudeApiMessage? Message { get; init; }

    [JsonPropertyName("error")]
    public JsonElement Error { get; init; }

    [JsonIgnore]
    public bool IsApiError => Error.ValueKind == JsonValueKind.String;
}
