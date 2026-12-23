namespace Laneforge.App.Sessions.Exceptions;

public sealed class SessionNotManagedException(Guid sessionId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Session not managed", ErrorCodes.AgentNotManaged, "This session is not managed by Laneforge.")
{
    public Guid SessionId { get; } = sessionId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "sessionId", sessionId } };
}
