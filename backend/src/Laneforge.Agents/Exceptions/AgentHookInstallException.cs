namespace Laneforge.Agents.Exceptions;

public sealed class AgentHookInstallException(AgentId agent, string message, AgentFailure failure, Exception? inner = null)
    : AgentFailureException(LaneforgeErrorKind.Failed, "Hook installation failed", AgentsErrorCodes.HookInstallFailed, agent, message, failure, inner);
