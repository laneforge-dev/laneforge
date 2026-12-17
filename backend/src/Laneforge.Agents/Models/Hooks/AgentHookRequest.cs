namespace Laneforge.Agents.Models.Hooks;

public abstract record AgentHookRequest(AgentHookKind Kind, string? ExternalSessionId, string? Cwd, ReadOnlyMemory<byte> Payload);
