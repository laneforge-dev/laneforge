namespace Laneforge.Git.Abstraction.GitHub;

public interface IGitHubIssues
{
    Task<IReadOnlyList<GitHubIssue>> ListOpenAsync(CancellationToken cancellationToken);
    Task<GitHubIssue?> GetAsync(int number, CancellationToken cancellationToken);
}
