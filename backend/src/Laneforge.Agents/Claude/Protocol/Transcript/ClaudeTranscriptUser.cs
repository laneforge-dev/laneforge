using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Agents.Claude.Protocol.Content;

namespace Laneforge.Agents.Claude.Protocol.Transcript;

internal sealed record ClaudeTranscriptUser : ClaudeTranscriptEntry
{
    [JsonPropertyName("message")]
    public ClaudeApiMessage? Message { get; init; }

    [JsonPropertyName("toolUseResult")]
    public JsonElement ToolUseResult { get; init; }
}
