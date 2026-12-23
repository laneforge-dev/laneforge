using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Hooks;

internal sealed record ClaudeHookPayloadJson
{
    [JsonPropertyName("session_id")]
    public string? SessionId { get; init; }

    [JsonPropertyName("cwd")]
    public string? Cwd { get; init; }

    [JsonPropertyName("hook_event_name")]
    public string? Event { get; init; }

    [JsonPropertyName("stop_hook_active")]
    public bool? StopHookActive { get; init; }

    [JsonPropertyName("tool_name")]
    public string? ToolName { get; init; }

    [JsonPropertyName("tool_use_id")]
    public string? ToolUseId { get; init; }

    [JsonPropertyName("mcp_server_name")]
    public string? McpServerName { get; init; }

    [JsonPropertyName("elicitation_id")]
    public string? ElicitationId { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("agent_id")]
    public string? AgentId { get; init; }

    [JsonPropertyName("decision_reason")]
    public string? DecisionReason { get; init; }
}
