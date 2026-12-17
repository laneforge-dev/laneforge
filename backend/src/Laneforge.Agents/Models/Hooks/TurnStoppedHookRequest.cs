namespace Laneforge.Agents.Models.Hooks;

public sealed record TurnStoppedHookRequest(string? ExternalSessionId, string? Cwd, bool AlreadyContinued, ReadOnlyMemory<byte> Payload)
    : AgentHookRequest(AgentHookKind.Stop, ExternalSessionId, Cwd, Payload);
