namespace Laneforge.App.Workspaces.Lanes.Deletions.Exceptions;

public sealed class LaneDeletionMainLaneException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Main lane cannot be deleted", ErrorCodes.LaneDeletionMainWorktree, $"Lane '{laneId}' is the repository's main checkout and cannot be deleted.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}
