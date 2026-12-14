namespace Laneforge.Agents.Exceptions;

public class AgentProtocolException(AgentId agent, string message, Exception? inner)
    : LaneforgeException(LaneforgeErrorKind.Failed, "Agent protocol error", AgentsErrorCodes.ProtocolError, message, inner)
{
    public AgentId Agent { get; } = agent;
}
