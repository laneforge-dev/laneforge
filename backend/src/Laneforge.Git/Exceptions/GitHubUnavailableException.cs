namespace Laneforge.Git.Exceptions;

public sealed class GitHubUnavailableException(GitHubAccess access)
    : LaneforgeException(LaneforgeErrorKind.Unavailable, "GitHub unavailable", GitErrorCodes.GitHubUnavailable, access.Message ?? "GitHub CLI is not available.")
{
    public GitHubAccess Access { get; } = access;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { ErrorValues.Reason, access.Availability.ToText() }, { "version", access.Version } };
}
