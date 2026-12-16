namespace Laneforge.App.Workspaces.Lanes.Exceptions;

public sealed class LaneGitUnavailableException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Lane is read-only", ErrorCodes.LaneGitUnavailable, $"Lane '{laneId}' is the main checkout or has no worktree on a branch. Git actions work in branch lanes.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}
