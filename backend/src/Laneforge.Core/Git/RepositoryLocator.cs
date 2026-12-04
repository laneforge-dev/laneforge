namespace Laneforge.Core.Git;

[SingletonService]
internal sealed class RepositoryLocator(IGitRepositoryReader gitReader)
{
    private static readonly string[] DefaultBaseBranches = ["main", "master"];

    public async Task<GitWorktree?> FindMainWorktreeAsync(string path, CancellationToken cancellationToken)
    {
        var root = await gitReader.FindWorktreeRootAsync(path, cancellationToken);
        if (root is null)
        {
            return null;
        }

        return (await gitReader.GetWorktreesAsync(root, cancellationToken)).FirstOrDefault(worktree => worktree.IsMain);
    }

    public async Task<string?> ResolveBaseBranchAsync(
        string repositoryPath,
        string? requestedBaseBranch,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(requestedBaseBranch))
        {
            return await gitReader.FindBranchCommitAsync(repositoryPath, requestedBaseBranch, cancellationToken) is not null
                ? requestedBaseBranch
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
