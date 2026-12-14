namespace Laneforge.Agents.Exceptions;

public sealed class AgentHookPayloadException(AgentId agent, AgentHookKind kind, string reason)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Invalid hook payload", AgentsErrorCodes.HookInvalidPayload, $"The {agent} {kind.ToText()} hook payload is invalid: {reason}")
{
    public AgentId Agent { get; } = agent;
    public AgentHookKind HookKind { get; } = kind;
}
