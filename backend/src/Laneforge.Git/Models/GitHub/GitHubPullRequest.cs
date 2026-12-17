namespace Laneforge.Git.Models.GitHub;

public sealed record GitHubPullRequest(int Number, string Title, string Url, GitHubPullRequestState State, bool IsDraft, GitHubChecks Checks, GitHubReview Review, bool? Mergeable);
