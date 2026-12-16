namespace Laneforge.App.Live.Exceptions;

public sealed class QueuedMessageNotFoundException(Guid sessionId, Guid messageId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Queued message not found", ErrorCodes.AgentMessageNotFound, $"Queued message '{messageId}' of session '{sessionId}' was not found.")
{
    public Guid SessionId { get; } = sessionId;

    public Guid MessageId { get; } = messageId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "sessionId", sessionId }, { "messageId", messageId } };
}
