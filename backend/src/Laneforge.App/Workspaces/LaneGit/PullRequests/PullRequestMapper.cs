using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.GitHub;

namespace Laneforge.App.Workspaces.LaneGit.PullRequests;

internal static class PullRequestMapper
{
    public static GitHubAvailabilityContract ToContract(GitHubAvailability availability) => availability switch
    {
        GitHubAvailability.Available => GitHubAvailabilityContract.Available,
        GitHubAvailability.NoGitHubRemote => GitHubAvailabilityContract.NoGitHubRemote,
        GitHubAvailability.SignedOut => GitHubAvailabilityContract.SignedOut,
        _ => GitHubAvailabilityContract.CliMissing
    };

    public static LanePullRequestContract ToContract(GitHubPullRequest pullRequest) =>
        new(
            pullRequest.Number,
            pullRequest.Title,
            pullRequest.Url,
            pullRequest.State switch
            {
                GitHubPullRequestState.Merged => PullRequestStateContract.Merged,
                GitHubPullRequestState.Closed => PullRequestStateContract.Closed,
                _ => PullRequestStateContract.Open
            },
            pullRequest.IsDraft,
            pullRequest.Checks switch
            {
                GitHubChecks.Pending => PullRequestChecksContract.Pending,
                GitHubChecks.Passing => PullRequestChecksContract.Passing,
                GitHubChecks.Failing => PullRequestChecksContract.Failing,
                _ => PullRequestChecksContract.None
            },
            pullRequest.Review switch
            {
                GitHubReview.ReviewRequired => PullRequestReviewContract.ReviewRequired,
                GitHubReview.Approved => PullRequestReviewContract.Approved,
                GitHubReview.ChangesRequested => PullRequestReviewContract.ChangesRequested,
                _ => PullRequestReviewContract.None
            },
            pullRequest.Mergeable);

    public static GitHubMergeMethod ToGitHub(PullRequestMergeMethodContract method) => method switch
    {
        PullRequestMergeMethodContract.Squash => GitHubMergeMethod.Squash,
        PullRequestMergeMethodContract.Rebase => GitHubMergeMethod.Rebase,
        _ => GitHubMergeMethod.Merge
    };
}
