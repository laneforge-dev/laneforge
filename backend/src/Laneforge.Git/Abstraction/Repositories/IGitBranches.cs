namespace Laneforge.Git.Abstraction.Repositories;

public interface IGitBranches
{
    Task<IReadOnlyList<GitBranch>> ListAsync(CancellationToken cancellationToken);
    Task<string?> CurrentAsync(CancellationToken cancellationToken);
    Task<string?> HeadAsync(string branch, CancellationToken cancellationToken);
    Task<string?> ForkPointAsync(string branch, CancellationToken cancellationToken);
    Task<bool> ExistsOnRemoteAsync(string remote, string branch, CancellationToken cancellationToken);
    Task CreateAsync(string branch, string startPoint, CancellationToken cancellationToken);
    Task DeleteAsync(string branch, bool force, CancellationToken cancellationToken);
}
