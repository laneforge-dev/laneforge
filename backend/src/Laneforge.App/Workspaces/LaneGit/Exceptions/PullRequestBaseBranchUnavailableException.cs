namespace Laneforge.App.Workspaces.LaneGit.Exceptions;

public sealed class PullRequestBaseBranchUnavailableException(string baseBranch)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Remote base branch unavailable", ErrorCodes.PullRequestBaseBranchUnavailable, $"The remote base branch 'origin/{baseBranch}' is not available.")
{
    public string BaseBranch { get; } = baseBranch;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "branch", baseBranch } };
}
