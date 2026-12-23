namespace Laneforge.Agents.Models.Hooks;

public sealed record WaitingHookRequest(string? ExternalSessionId, string? Cwd, ReadOnlyMemory<byte> Payload)
    : AgentHookRequest(AgentHookKind.Wait, ExternalSessionId, Cwd, Payload);
