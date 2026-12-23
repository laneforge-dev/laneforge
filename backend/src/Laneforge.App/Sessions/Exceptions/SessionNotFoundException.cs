namespace Laneforge.App.Sessions.Exceptions;

public sealed class SessionNotFoundException(Guid sessionId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Session not found", ErrorCodes.AgentNotFound, "This session no longer exists.")
{
    public Guid SessionId { get; } = sessionId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "sessionId", sessionId } };
}
