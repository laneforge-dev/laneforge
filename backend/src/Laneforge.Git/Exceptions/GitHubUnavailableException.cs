namespace Laneforge.Git.Exceptions;

public sealed class GitHubUnavailableException(GitHubAccess access)
    : LaneforgeException(LaneforgeErrorKind.Unavailable, "GitHub unavailable", GitErrorCodes.GitHubUnavailable, access.Message ?? "GitHub CLI is not available.")
{
    public GitHubAccess Access { get; } = access;
}
