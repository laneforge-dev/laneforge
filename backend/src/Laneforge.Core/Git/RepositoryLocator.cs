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

        foreach (var candidate in DefaultBaseBranches)
        {
            if (await gitReader.FindBranchCommitAsync(repositoryPath, candidate, cancellationToken) is not null)
            {
                return candidate;
            }
        }

        return null;
    }
}
