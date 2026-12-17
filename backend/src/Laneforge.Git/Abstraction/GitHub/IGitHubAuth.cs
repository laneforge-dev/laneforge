namespace Laneforge.Git.Abstraction.GitHub;

public interface IGitHubAuth
{
    Task<GitHubAccess> StatusAsync(CancellationToken cancellationToken);
}
