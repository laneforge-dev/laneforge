namespace Laneforge.App.Sessions.Exceptions;

public sealed class SessionArchiveActiveException(Guid sessionId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Session active", ErrorCodes.AgentArchiveActive, $"Session '{sessionId}' is running and cannot be archived.")
{
    public Guid SessionId { get; } = sessionId;
}
