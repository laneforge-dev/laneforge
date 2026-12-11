namespace Laneforge.Contracts.Features.LaneGit.Models;

public sealed record LanePullRequestContract(
    int Number,
    string Title,
    string Url,
    PullRequestStateContract State,
    bool IsDraft,
    PullRequestChecksContract Checks,
    PullRequestReviewContract Review,
    bool? Mergeable);
