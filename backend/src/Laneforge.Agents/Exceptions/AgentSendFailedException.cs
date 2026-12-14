namespace Laneforge.Agents.Exceptions;

public sealed class AgentSendFailedException(AgentId agent, string message, Exception? inner)
    : LaneforgeException(LaneforgeErrorKind.Failed, "Agent send failed", AgentsErrorCodes.SendFailed, message, inner)
{
    public AgentId Agent { get; } = agent;
}
