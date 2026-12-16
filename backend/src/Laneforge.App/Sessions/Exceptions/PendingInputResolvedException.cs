namespace Laneforge.App.Sessions.Exceptions;

public sealed class PendingInputResolvedException(Guid pendingInputId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Pending input resolved", ErrorCodes.PendingInputResolved, $"Pending input '{pendingInputId}' was already resolved.")
{
    public Guid PendingInputId { get; } = pendingInputId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "pendingInputId", pendingInputId } };
}
