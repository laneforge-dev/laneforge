namespace Laneforge.Git.Abstraction.GitHub;

public interface IGitHubPr
{
    Task<GitHubPullRequestCreated> CreateAsync(GitHubPullRequestCreate request, CancellationToken cancellationToken);
    Task<GitHubPullRequest?> ViewForBranchAsync(string branch, CancellationToken cancellationToken);
    Task MergeAsync(int number, GitHubMergeMethod method, CancellationToken cancellationToken);
}
