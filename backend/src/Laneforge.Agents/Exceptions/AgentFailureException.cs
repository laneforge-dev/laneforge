namespace Laneforge.Agents.Exceptions;

public abstract class AgentFailureException(LaneforgeErrorKind kind, string title, string errorCode, AgentId agent, string message, AgentFailure failure, Exception? inner)
    : LaneforgeException(kind, title, errorCode, message, inner)
{
    public AgentId Agent { get; } = agent;
    public AgentFailure Failure { get; } = failure;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues
    {
        { "agentId", agent.Value },
        { ErrorValues.Reason, failure.Reason.ToText() },
        { ErrorValues.Detail, failure.Detail },
        { "subject", failure.Subject }
    };
}
