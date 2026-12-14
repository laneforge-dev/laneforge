namespace Laneforge.App.Sessions.Exceptions;

public sealed class SessionActiveException(Guid sessionId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Session active", ErrorCodes.AgentSessionActive, $"Session '{sessionId}' is still active in a terminal.")
{
    public Guid SessionId { get; } = sessionId;
}
