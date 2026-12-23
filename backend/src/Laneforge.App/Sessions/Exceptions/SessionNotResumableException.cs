namespace Laneforge.App.Sessions.Exceptions;

public sealed class SessionNotResumableException(Guid sessionId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Session not resumable", ErrorCodes.AgentNotResumable, "This session cannot be resumed.")
{
    public Guid SessionId { get; } = sessionId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "sessionId", sessionId } };
}
