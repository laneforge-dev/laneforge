namespace Laneforge.Agents.Models.Hooks;

public sealed record ToolStartingHookRequest(string? ExternalSessionId, string? Cwd, string ToolName, string? ToolUseId, ReadOnlyMemory<byte> Payload)
    : AgentHookRequest(AgentHookKind.PreToolUse, ExternalSessionId, Cwd, Payload);
