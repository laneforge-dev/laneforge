namespace Laneforge.App.Sessions.Exceptions;

public sealed class SessionImportNotFoundException(string agentId, string externalSessionId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Session not found", ErrorCodes.SessionImportNotFound, $"Session '{externalSessionId}' of agent '{agentId}' was not found.")
{
    public string AgentId { get; } = agentId;

    public string ExternalSessionId { get; } = externalSessionId;
}
