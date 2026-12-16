namespace Laneforge.App.Workspaces.LaneGit.Exceptions;

public sealed class PullRequestBranchInvalidException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Lane branch is invalid", ErrorCodes.PullRequestBranchInvalid, "The worktree must be on its lane branch, not the base branch.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}
