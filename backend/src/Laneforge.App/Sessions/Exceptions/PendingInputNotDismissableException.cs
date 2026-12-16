namespace Laneforge.App.Sessions.Exceptions;

public sealed class PendingInputNotDismissableException(Guid pendingInputId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Pending input not dismissable", ErrorCodes.PendingInputNotDismissable, $"Pending input '{pendingInputId}' must be answered, not dismissed.")
{
    public Guid PendingInputId { get; } = pendingInputId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "pendingInputId", pendingInputId } };
}
