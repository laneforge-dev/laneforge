namespace Laneforge.Agents.Exceptions;

public sealed class AgentSendFailedException(AgentId agent, string message, AgentFailure failure, Exception? inner = null)
    : AgentFailureException(LaneforgeErrorKind.Failed, "Agent send failed", AgentsErrorCodes.SendFailed, agent, message, failure, inner);
