namespace Laneforge.Agents.Exceptions;

public sealed class AgentLiveUnavailableException(AgentId agent, string message, AgentFailure failure, Exception? inner = null)
    : AgentFailureException(LaneforgeErrorKind.Unavailable, "Live session unavailable", AgentsErrorCodes.LiveUnavailable, agent, message, failure, inner);
