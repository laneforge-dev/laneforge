namespace Laneforge.App.Workspaces.LaneGit.Exceptions;

public sealed class PullRequestWorkingTreeDirtyException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Working tree is not clean", ErrorCodes.PullRequestWorkingTreeDirty, "Commit or discard every lane change before creating a pull request.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}
