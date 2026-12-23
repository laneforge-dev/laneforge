namespace Laneforge.App.Sessions.Exceptions;

public sealed class PendingInputResolvedException(Guid pendingInputId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Pending input resolved", ErrorCodes.PendingInputResolved, "This request was already answered.")
{
    public Guid PendingInputId { get; } = pendingInputId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "pendingInputId", pendingInputId } };
}
