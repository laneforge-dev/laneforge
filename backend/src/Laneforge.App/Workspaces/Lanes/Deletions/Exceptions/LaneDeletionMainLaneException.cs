namespace Laneforge.App.Workspaces.Lanes.Deletions.Exceptions;

public sealed class LaneDeletionMainLaneException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Main lane cannot be deleted", ErrorCodes.LaneDeletionMainWorktree, "The main checkout cannot be deleted.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}
