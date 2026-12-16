namespace Laneforge.Agents.Exceptions;

public sealed record AgentFailure(AgentFailureReason Reason, string? Detail = null, string? Subject = null)
{
    public static AgentFailure From(Exception exception) =>
        exception is AgentFailureException known ? known.Failure : new AgentFailure(AgentFailureReason.Rejected, exception.Message);
}
