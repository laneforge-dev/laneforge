namespace Laneforge.App.Workspaces.Lanes.Exceptions;

public sealed class LaneGitUnavailableException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Lane is read-only", ErrorCodes.LaneGitUnavailable, "Git actions need a lane with its own branch and worktree.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}
