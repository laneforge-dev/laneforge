namespace Laneforge.Agents.Exceptions;

public sealed class AgentTranscriptDeleteException(AgentId agent, string? externalSessionId, TranscriptDeleteProblem problem, string explanation, IReadOnlyDictionary<string, string>? values = null)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Transcript not deleted", AgentsErrorCodes.TranscriptNotDeleted, $"The {agent} transcript could not be deleted: {explanation}")
{
    public AgentId Agent { get; } = agent;
    public string? ExternalSessionId { get; } = externalSessionId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues(values ?? ErrorValues.Empty)
    {
        { "agentId", agent.Value },
        { "externalSessionId", externalSessionId },
        { ErrorValues.Reason, problem.ToText() }
    };
}
