namespace Laneforge.App.Sessions.Exceptions;

public sealed class SessionAlreadyManagedException(Guid sessionId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Session already managed", ErrorCodes.AgentAlreadyManaged, $"Session '{sessionId}' is already managed by Laneforge.")
{
    public Guid SessionId { get; } = sessionId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "sessionId", sessionId } };
}
