namespace Laneforge.Git.GitHub;

internal static class GitHubPullRequestMapper
{
    public static GitHubPullRequest Map(GhPullRequestJson json) => new(
        json.Number,
        json.Title ?? string.Empty,
        json.Url ?? string.Empty,
        State(json.State),
        json.IsDraft,
        GitHubCheckRollup.Of(json.StatusCheckRollup),
        Review(json.ReviewDecision),
        Mergeable(json.Mergeable));

    private static GitHubPullRequestState State(string? state) => state?.ToUpperInvariant() switch
    {
        "MERGED" => GitHubPullRequestState.Merged,
        "CLOSED" => GitHubPullRequestState.Closed,
        _ => GitHubPullRequestState.Open
    };

    private static GitHubReview Review(string? decision) => decision?.ToUpperInvariant() switch
    {
        "APPROVED" => GitHubReview.Approved,
        "CHANGES_REQUESTED" => GitHubReview.ChangesRequested,
        "REVIEW_REQUIRED" => GitHubReview.ReviewRequired,
        _ => GitHubReview.None
    };

    private static bool? Mergeable(string? mergeable) => mergeable?.ToUpperInvariant() switch
    {
        "MERGEABLE" => true,
        "CONFLICTING" => false,
        _ => null
    };
}
