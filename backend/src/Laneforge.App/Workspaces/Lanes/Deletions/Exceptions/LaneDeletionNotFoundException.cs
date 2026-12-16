namespace Laneforge.App.Workspaces.Lanes.Deletions.Exceptions;

public sealed class LaneDeletionNotFoundException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "No pending deletion", ErrorCodes.LaneDeletionNotPending, $"Lane '{laneId}' has no pending deletion.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}
