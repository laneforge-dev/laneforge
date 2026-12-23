using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Agents.Claude.Protocol.Content;

namespace Laneforge.Agents.Claude.Protocol.Stream;

internal sealed record ClaudeUserMessage : ClaudeStreamMessage
{
    [JsonPropertyName("message")]
    public ClaudeApiMessage? Message { get; init; }

    [JsonPropertyName("tool_use_result")]
    public JsonElement ToolUseResult { get; init; }
}
