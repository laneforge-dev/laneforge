using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Core.Agents.Claude.Protocol.Content;

namespace Laneforge.Core.Agents.Claude.Protocol.Stream;

internal sealed record ClaudeUserMessage : ClaudeStreamMessage
{
    [JsonPropertyName("message")]
    public ClaudeApiMessage? Message { get; init; }

    [JsonPropertyName("tool_use_result")]
    public JsonElement ToolUseResult { get; init; }
}
