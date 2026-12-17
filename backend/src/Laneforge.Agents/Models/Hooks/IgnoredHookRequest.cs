namespace Laneforge.Agents.Models.Hooks;

public sealed record IgnoredHookRequest(AgentHookKind Kind, ReadOnlyMemory<byte> Payload)
    : AgentHookRequest(Kind, null, null, Payload);
