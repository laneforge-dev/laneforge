namespace Laneforge.Agents.Exceptions;

public class AgentProtocolException(AgentId agent, string message, AgentFailure failure, Exception? inner = null)
    : AgentFailureException(LaneforgeErrorKind.Failed, "Agent protocol error", AgentsErrorCodes.ProtocolError, agent, message, failure, inner);
