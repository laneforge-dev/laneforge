using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Features.LiveSessions.Models;

public sealed record ClaudePreToolUseHookInputContract(
    [property: JsonPropertyName("session_id")] string? SessionId,
    [property: JsonPropertyName("tool_name")] string? ToolName,
    [property: JsonPropertyName("tool_use_id")] string? ToolUseId);
