namespace Laneforge.Agents.Exceptions;

public sealed class AgentNotFoundException(AgentId agent)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Agent not found", AgentsErrorCodes.Unknown, $"Agent '{agent}' is not known.")
{
    public AgentId Agent { get; } = agent;
}
