namespace Laneforge.Git.GitHub;

internal static class GitHubErrors
{
    public const string CliMissingMessage = "Install the GitHub CLI (gh), then try again.";

    public const string SignedOutMessage = "Run 'gh auth login' in a terminal, then try again.";

    public const string NoGitHubRemoteMessage = "Pull requests need a GitHub remote. This repository's origin isn't on GitHub.";

    private const int AuthRequiredExitCode = 4;

    public static GitHubUnavailableException CliMissing() =>
        new(new GitHubAccess(GitHubAvailability.CliMissing, null, null, CliMissingMessage));

    public static bool IsNoPullRequest(string standardError) =>
        standardError.Contains("no pull requests found", StringComparison.OrdinalIgnoreCase)
        || standardError.Contains("no open pull requests", StringComparison.OrdinalIgnoreCase)
        || standardError.Contains("Could not resolve to a PullRequest", StringComparison.OrdinalIgnoreCase);

    public static bool IsNoIssue(string standardError) =>
        standardError.Contains("Could not resolve to an issue", StringComparison.OrdinalIgnoreCase)
        || standardError.Contains("Could not resolve to an Issue", StringComparison.OrdinalIgnoreCase);

    public static LaneforgeException Classify(GhCommand command, string executable, int exitCode, string standardError, int? number)
    {
        if (exitCode == AuthRequiredExitCode || standardError.Contains("gh auth login", StringComparison.OrdinalIgnoreCase))
        {
            return new GitHubUnavailableException(new GitHubAccess(GitHubAvailability.SignedOut, executable, null, SignedOutMessage));
        }

        if (standardError.Contains("none of the git remotes configured for this repository point to a known GitHub host", StringComparison.OrdinalIgnoreCase))
        {
            return new GitHubUnavailableException(new GitHubAccess(GitHubAvailability.NoGitHubRemote, executable, null, NoGitHubRemoteMessage));
        }

        if (number is { } pullRequest && command == GhCommand.PrMerge
            && standardError.Contains("Could not resolve to a PullRequest", StringComparison.OrdinalIgnoreCase))
        {
            return new GitHubPullRequestNotFoundException(pullRequest);
        }

        return new GitHubCommandException(command, exitCode, standardError);
    }
}
