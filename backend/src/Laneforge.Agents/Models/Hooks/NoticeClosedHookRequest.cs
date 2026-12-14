namespace Laneforge.Agents.Models.Hooks;

public sealed record NoticeClosedHookRequest(string? ExternalSessionId, string? Cwd, string NoticeId, ReadOnlyMemory<byte> Payload)
    : AgentHookRequest(AgentHookKind.Activity, ExternalSessionId, Cwd, Payload);
