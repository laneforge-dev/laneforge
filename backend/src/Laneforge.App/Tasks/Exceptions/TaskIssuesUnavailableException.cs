using Laneforge.Git.Models.GitHub;

namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskIssuesUnavailableException(GitHubAvailability availability)
    : LaneforgeException(LaneforgeErrorKind.Unavailable, "GitHub issues unavailable", CodeFor(availability), MessageFor(availability))
{
    public GitHubAvailability Availability { get; } = availability;

    private static string CodeFor(GitHubAvailability availability) => availability switch
    {
        GitHubAvailability.NoGitHubRemote => ErrorCodes.TaskIssuesNoGitHubRemote,
        GitHubAvailability.CliMissing => ErrorCodes.TaskIssuesCliMissing,
        _ => ErrorCodes.TaskIssuesSignedOut
    };

    private static string MessageFor(GitHubAvailability availability) => availability switch
    {
        GitHubAvailability.NoGitHubRemote => "This repository has no GitHub remote.",
        GitHubAvailability.CliMissing => "Install the GitHub CLI (gh), then try again.",
        _ => "The GitHub CLI is not signed in."
    };
}
