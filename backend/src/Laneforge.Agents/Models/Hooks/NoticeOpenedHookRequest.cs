namespace Laneforge.Agents.Models.Hooks;

public sealed record NoticeOpenedHookRequest(string? ExternalSessionId, string? Cwd, PendingInputRequest Request, ReadOnlyMemory<byte> Payload)
    : AgentHookRequest(AgentHookKind.Activity, ExternalSessionId, Cwd, Payload);
