using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Features.LiveSessions.Models;

public sealed record ClaudePendingInputHookContract(
    [property: JsonPropertyName("session_id")] string? SessionId,
    [property: JsonPropertyName("hook_event_name")] string? Event,
    [property: JsonPropertyName("tool_name")] string? ToolName,
    [property: JsonPropertyName("tool_use_id")] string? ToolUseId,
    [property: JsonPropertyName("tool_input")] JsonElement ToolInput,
    [property: JsonPropertyName("permission_suggestions")] JsonElement PermissionSuggestions,
    [property: JsonPropertyName("notification_type")] string? NotificationType,
    [property: JsonPropertyName("mcp_server_name")] string? McpServerName,
    [property: JsonPropertyName("elicitation_id")] string? ElicitationId,
    [property: JsonPropertyName("message")] string? Message,
    [property: JsonPropertyName("agent_id")] string? AgentId);
