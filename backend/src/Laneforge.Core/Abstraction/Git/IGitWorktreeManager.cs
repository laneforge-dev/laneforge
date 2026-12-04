namespace Laneforge.Core.Abstraction.Git;

internal interface IGitWorktreeManager
{
    Task<string> CreateAsync(
        string repositoryPath,
        string worktreePath,
        string branch,
        string startPoint,
        CancellationToken cancellationToken);

    Task RemoveAsync(
        string repositoryPath,
        string worktreePath,
        bool force,
        CancellationToken cancellationToken);

    Task DeleteBranchAsync(
        string repositoryPath,
        string branch,
        bool force,
        CancellationToken cancellationToken);

    Task PruneAsync(string repositoryPath, CancellationToken cancellationToken);
}
