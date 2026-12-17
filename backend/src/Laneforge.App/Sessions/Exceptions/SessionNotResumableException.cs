namespace Laneforge.App.Sessions.Exceptions;

public sealed class SessionNotResumableException(Guid sessionId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Session not resumable", ErrorCodes.AgentNotResumable, $"Session '{sessionId}' cannot be resumed.")
{
    public Guid SessionId { get; } = sessionId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "sessionId", sessionId } };
}
