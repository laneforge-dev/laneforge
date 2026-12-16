namespace Laneforge.Agents.Exceptions;

public sealed class AgentUnavailableException(AgentReadiness readiness)
    : LaneforgeException(LaneforgeErrorKind.Unavailable, "Agent unavailable", AgentsErrorCodes.Unavailable, readiness.Message)
{
    public AgentReadiness Readiness { get; } = readiness;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "agentId", readiness.Agent.Value }, { "step", readiness.FailedStep?.ToText() } };
}
