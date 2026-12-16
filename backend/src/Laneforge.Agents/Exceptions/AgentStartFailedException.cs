namespace Laneforge.Agents.Exceptions;

public sealed class AgentStartFailedException(AgentId agent, string message, AgentFailure failure, Exception? inner = null)
    : AgentFailureException(LaneforgeErrorKind.Failed, "Agent start failed", AgentsErrorCodes.StartFailed, agent, message, failure, inner);
