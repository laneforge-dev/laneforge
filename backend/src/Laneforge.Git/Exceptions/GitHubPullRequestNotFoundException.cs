namespace Laneforge.Git.Exceptions;

public sealed class GitHubPullRequestNotFoundException(int number)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Pull request not found", GitErrorCodes.PullRequestNotFound, $"Pull request #{number} does not exist.")
{
    public int Number { get; } = number;
}
