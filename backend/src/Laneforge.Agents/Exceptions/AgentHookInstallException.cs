namespace Laneforge.Agents.Exceptions;

public sealed class AgentHookInstallException(AgentId agent, string message, Exception? inner)
    : LaneforgeException(LaneforgeErrorKind.Failed, "Hook installation failed", AgentsErrorCodes.HookInstallFailed, message, inner)
{
    public AgentId Agent { get; } = agent;
}
