namespace Laneforge.Agents.Exceptions;

public sealed class AgentStartFailedException(AgentId agent, string message, Exception? inner)
    : LaneforgeException(LaneforgeErrorKind.Failed, "Agent start failed", AgentsErrorCodes.StartFailed, message, inner)
{
    public AgentId Agent { get; } = agent;
}
