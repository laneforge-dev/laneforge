namespace Laneforge.Contracts.Workspaces.Models;

public sealed record LanePullRequestContract(
    int Number,
    string Title,
    string Url,
    PullRequestStateContract State,
    bool IsDraft,
    PullRequestChecksContract Checks,
    PullRequestReviewContract Review,
    bool? Mergeable);
