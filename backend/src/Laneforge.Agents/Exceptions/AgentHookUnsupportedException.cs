namespace Laneforge.Agents.Exceptions;

public sealed class AgentHookUnsupportedException(AgentId agent, AgentHookKind kind)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Hook not supported", AgentsErrorCodes.HookUnsupported, $"Agent '{agent}' does not use the {kind.ToText()} hook.")
{
    public AgentId Agent { get; } = agent;
    public AgentHookKind HookKind { get; } = kind;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "agentId", agent.Value }, { "hook", kind.ToText() } };
}
