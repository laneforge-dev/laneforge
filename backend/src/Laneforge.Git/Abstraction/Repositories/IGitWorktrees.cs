namespace Laneforge.Git.Abstraction.Repositories;

public interface IGitWorktrees
{
    Task<IReadOnlyList<GitWorktree>> ListAsync(CancellationToken cancellationToken);
    Task<GitWorktree> AddAsync(GitWorktreeAdd request, CancellationToken cancellationToken);
    Task RemoveAsync(string path, bool force, CancellationToken cancellationToken);
    Task PruneAsync(CancellationToken cancellationToken);
}
