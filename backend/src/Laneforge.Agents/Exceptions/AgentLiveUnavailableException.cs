namespace Laneforge.Agents.Exceptions;

public sealed class AgentLiveUnavailableException(AgentId agent, string message)
    : LaneforgeException(LaneforgeErrorKind.Unavailable, "Live session unavailable", AgentsErrorCodes.LiveUnavailable, message)
{
    public AgentId Agent { get; } = agent;
}
