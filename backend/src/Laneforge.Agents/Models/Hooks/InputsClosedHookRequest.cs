namespace Laneforge.Agents.Models.Hooks;

public sealed record InputsClosedHookRequest(string? ExternalSessionId, string? Cwd, PendingInputStatus Status, ReadOnlyMemory<byte> Payload)
    : AgentHookRequest(AgentHookKind.Activity, ExternalSessionId, Cwd, Payload);
