using Laneforge.Core.Git.Exceptions;

namespace Laneforge.Core.Git;

[SingletonService]
internal sealed class RepositoryLocator(IGitRepositoryReader gitReader)
{
    private static readonly string[] DefaultBaseBranches = ["main", "master"];

    public async Task<LocatedRepository> LocateAsync(string path, string? baseBranch, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(path))
        {
            throw new RepositoryFolderNotFoundException(path);
        }

        var root = await gitReader.FindWorktreeRootAsync(path, cancellationToken)
                   ?? throw new NotAGitRepositoryException(path);
        var mainWorktree = await FindMainWorktreeFromRootAsync(root, cancellationToken);
        if (mainWorktree is null || mainWorktree.IsBare)
        {
            throw new BareRepositoryException(path);
        }

        var requestedBranch = string.IsNullOrWhiteSpace(baseBranch) ? null : baseBranch;
        var resolvedBranch = await ResolveBaseBranchAsync(mainWorktree.Path, requestedBranch, cancellationToken)
                             ?? throw new BaseBranchNotFoundException(requestedBranch);
        return new LocatedRepository(mainWorktree.Path, resolvedBranch);
    }

    public async Task<GitWorktree?> FindMainWorktreeAsync(string path, CancellationToken cancellationToken)
    {
        var root = await gitReader.FindWorktreeRootAsync(path, cancellationToken);
        return root is null ? null : await FindMainWorktreeFromRootAsync(root, cancellationToken);
    }

    private async Task<GitWorktree?> FindMainWorktreeFromRootAsync(string root, CancellationToken cancellationToken) =>
        (await gitReader.GetWorktreesAsync(root, cancellationToken)).FirstOrDefault(worktree => worktree.IsMain);

    private async Task<string?> ResolveBaseBranchAsync(
        string repositoryPath,
        string? requestedBranch,
        CancellationToken cancellationToken)
    {
        if (requestedBranch is not null)
        {
            return await gitReader.FindBranchCommitAsync(repositoryPath, requestedBranch, cancellationToken) is not null
                ? requestedBranch
                : null;
        }

        return await FindDefaultBaseBranchAsync(repositoryPath, cancellationToken);
    }

    public async Task<string?> FindDefaultBaseBranchAsync(string repositoryPath, CancellationToken cancellationToken)
    {
        foreach (var candidate in DefaultBaseBranches)
        {
            if (await gitReader.FindBranchCommitAsync(repositoryPath, candidate, cancellationToken) is not null)
            {
                return candidate;
            }
        }

        var remoteDefault = await gitReader.FindRemoteDefaultBranchAsync(repositoryPath, cancellationToken);
        if (await HasCommitAsync(repositoryPath, remoteDefault, cancellationToken))
        {
            return remoteDefault;
        }

        var current = await gitReader.GetCurrentBranchAsync(repositoryPath, cancellationToken);
        return await HasCommitAsync(repositoryPath, current, cancellationToken) ? current : null;
    }

    private async Task<bool> HasCommitAsync(string repositoryPath, string? branch, CancellationToken cancellationToken) =>
        branch is not null && await gitReader.FindBranchCommitAsync(repositoryPath, branch, cancellationToken) is not null;
}
