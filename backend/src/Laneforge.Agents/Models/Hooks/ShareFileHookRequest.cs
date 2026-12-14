namespace Laneforge.Agents.Models.Hooks;

public sealed record ShareFileHookRequest(string? ExternalSessionId, string? Cwd, string Path, string? Caption, ReadOnlyMemory<byte> Payload)
    : AgentHookRequest(AgentHookKind.ShareFile, ExternalSessionId, Cwd, Payload);
