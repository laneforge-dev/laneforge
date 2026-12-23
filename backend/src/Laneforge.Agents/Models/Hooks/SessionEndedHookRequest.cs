namespace Laneforge.Agents.Models.Hooks;

public sealed record SessionEndedHookRequest(string? ExternalSessionId, string? Cwd, ReadOnlyMemory<byte> Payload)
    : AgentHookRequest(AgentHookKind.SessionEnd, ExternalSessionId, Cwd, Payload);
