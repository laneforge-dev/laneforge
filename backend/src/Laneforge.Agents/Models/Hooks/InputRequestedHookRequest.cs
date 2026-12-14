namespace Laneforge.Agents.Models.Hooks;

public sealed record InputRequestedHookRequest(string? ExternalSessionId, string? Cwd, PendingInputRequest Request, string InputFingerprint, ReadOnlyMemory<byte> Payload)
    : AgentHookRequest(AgentHookKind.PermissionRequest, ExternalSessionId, Cwd, Payload);
