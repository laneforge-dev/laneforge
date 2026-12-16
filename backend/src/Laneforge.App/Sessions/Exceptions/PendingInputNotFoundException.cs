namespace Laneforge.App.Sessions.Exceptions;

public sealed class PendingInputNotFoundException(Guid pendingInputId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Pending input not found", ErrorCodes.PendingInputNotFound, $"Pending input '{pendingInputId}' was not found.")
{
    public Guid PendingInputId { get; } = pendingInputId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "pendingInputId", pendingInputId } };
}
