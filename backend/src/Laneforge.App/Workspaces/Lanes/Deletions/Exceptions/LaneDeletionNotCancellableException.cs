namespace Laneforge.App.Workspaces.Lanes.Deletions.Exceptions;

public sealed class LaneDeletionNotCancellableException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Deletion already started", ErrorCodes.LaneDeletionNotCancellable, "The deletion of this lane has started and can no longer be canceled.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}
