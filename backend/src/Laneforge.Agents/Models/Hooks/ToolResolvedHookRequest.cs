namespace Laneforge.Agents.Models.Hooks;

public sealed record ToolResolvedHookRequest(string? ExternalSessionId, string? Cwd, string ToolName, string? ToolUseId, string InputFingerprint, ReadOnlyMemory<byte> Payload)
    : AgentHookRequest(AgentHookKind.Activity, ExternalSessionId, Cwd, Payload);
