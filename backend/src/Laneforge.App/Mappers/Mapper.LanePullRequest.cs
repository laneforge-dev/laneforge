using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.GitHub;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static LanePullRequestContract Map(GitHubPullRequest pullRequest) =>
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
}
