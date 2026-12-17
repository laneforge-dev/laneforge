namespace Laneforge.Git.Repositories;

[SingletonService]
internal sealed class GitLocator(GitServices services)
{
    private static readonly string[] Conventional = ["main", "master"];

    public async Task<GitRepositoryLocation> LocateAsync(string path, string? baseBranch, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(path))
        {
            throw new RepositoryFolderNotFoundException(path);
        }

        var directories = await services.Directories.ResolveAsync(path, cancellationToken);
        if (directories.IsBare)
        {
            throw new BareRepositoryException(path);
        }

        var context = new GitContext(services, path, null, false);
        var worktrees = await context.ReadAsync<WorktreeListParser, IReadOnlyList<GitWorktree>>(GitCommand.WorktreeList, GitArguments.WorktreeList, cancellationToken);
        var mainPath = worktrees.Count > 0 ? worktrees[0].Path : directories.WorktreeRoot ?? path;
        var refs = await RefsAsync(context, cancellationToken);
        var requested = string.IsNullOrWhiteSpace(baseBranch) ? null : baseBranch;
        var resolved = requested is null ? DefaultBase(refs) : Contains(refs.Branches, requested) ? requested : null;
        return resolved is null
            ? throw new BaseBranchNotFoundException(requested)
            : new GitRepositoryLocation(mainPath, resolved);
    }

    public async Task<GitRepositorySummary> SummaryAsync(string path, CancellationToken cancellationToken)
    {
        var directories = await services.Directories.ResolveAsync(path, cancellationToken);
        var refs = await RefsAsync(new GitContext(services, path, null, false), cancellationToken);
        return new GitRepositorySummary(
            directories.WorktreeRoot ?? directories.CommonDirectory,
            refs.CurrentBranch,
            CommittedAt(refs.Branches, refs.CurrentBranch),
            DefaultBase(refs));
    }

    private static Task<ForEachRefResult> RefsAsync(GitContext context, CancellationToken cancellationToken) =>
        context.ReadAsync<ForEachRefParser, ForEachRefResult>(GitCommand.ForEachRef, GitArguments.BranchesWithOriginHead, cancellationToken);

    private static string? DefaultBase(ForEachRefResult refs)
    {
        if (refs.OriginHeadBranch is { } originHead && Contains(refs.Branches, originHead))
        {
            return originHead;
        }

        foreach (var candidate in Conventional)
        {
            if (Contains(refs.Branches, candidate))
            {
                return candidate;
            }
        }

        return refs.CurrentBranch is { } current && Contains(refs.Branches, current) ? current : null;
    }

    private static bool Contains(IReadOnlyList<GitRef> branches, string name) => IndexOf(branches, name) >= 0;

    private static DateTimeOffset? CommittedAt(IReadOnlyList<GitRef> branches, string? name) =>
        name is not null && IndexOf(branches, name) is var index and >= 0 ? branches[index].CommittedAt : null;

    private static int IndexOf(IReadOnlyList<GitRef> branches, string name)
    {
        for (var index = 0; index < branches.Count; index++)
        {
            if (string.Equals(branches[index].Name, name, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }
}
