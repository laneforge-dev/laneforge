namespace Laneforge.Agents.Models.Hooks;

public sealed record SessionStartedHookRequest(string? ExternalSessionId, string? Cwd, ReadOnlyMemory<byte> Payload)
    : AgentHookRequest(AgentHookKind.SessionStart, ExternalSessionId, Cwd, Payload);
