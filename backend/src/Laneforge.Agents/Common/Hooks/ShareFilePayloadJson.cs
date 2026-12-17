using System.Text.Json.Serialization;

namespace Laneforge.Agents.Common.Hooks;

internal sealed record ShareFilePayloadJson(
    [property: JsonPropertyName("session_id")] string? SessionId,
    [property: JsonPropertyName("cwd")] string? Cwd,
    [property: JsonPropertyName("path")] string? Path,
    [property: JsonPropertyName("caption")] string? Caption,
    [property: JsonPropertyName("tool_use_id")] string? ToolUseId);
