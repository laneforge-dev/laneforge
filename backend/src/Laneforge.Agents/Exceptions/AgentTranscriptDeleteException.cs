namespace Laneforge.Agents.Exceptions;

public sealed class AgentTranscriptDeleteException(AgentId agent, string? externalSessionId, string reason)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Transcript not deleted", AgentsErrorCodes.TranscriptNotDeleted, $"The {agent} transcript could not be deleted: {reason}")
{
    public AgentId Agent { get; } = agent;
    public string? ExternalSessionId { get; } = externalSessionId;
}
