namespace Laneforge.App.Workspaces.LaneGit.Exceptions;

public sealed class PullRequestNoCommitsException(string baseBranch)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "No committed changes", ErrorCodes.PullRequestNoCommits, $"The lane needs at least one commit ahead of '{baseBranch}'.")
{
    public string BaseBranch { get; } = baseBranch;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "branch", baseBranch } };
}
