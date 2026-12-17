namespace Laneforge.Git.Repositories;

internal sealed class GitBranchCommands(GitContext context) : IGitBranches
{
    public async Task<IReadOnlyList<GitBranch>> ListAsync(CancellationToken cancellationToken)
    {
        var refs = await context.ReadAsync<ForEachRefParser, ForEachRefResult>(GitCommand.ForEachRef, GitArguments.Branches, cancellationToken);
        var branches = new GitBranch[refs.Branches.Count];
        for (var index = 0; index < branches.Length; index++)
        {
            branches[index] = new GitBranch(refs.Branches[index].Name, refs.Branches[index].Commit);
        }

        return branches;
    }

    public Task<string?> CurrentAsync(CancellationToken cancellationToken) =>
        GitRevisions.CurrentBranchAsync(context, cancellationToken);

    public Task<string?> HeadAsync(string branch, CancellationToken cancellationToken) =>
        BranchHeadAsync(context, branch, cancellationToken);

    public async Task<string?> ForkPointAsync(string branch, CancellationToken cancellationToken)
    {
        try
        {
            return await context.ReadAsync<ReflogForkParser, string?>(
                GitCommand.Reflog,
                ["reflog", "show", "--format=%H%x00%gs", $"refs/heads/{branch}", "--"],
                cancellationToken);
        }
        catch (GitRevisionNotFoundException)
        {
            return null;
        }
    }

    public async Task<bool> ExistsOnRemoteAsync(string remote, string branch, CancellationToken cancellationToken) =>
        await GitRevisions.ResolveAsync(context, $"refs/remotes/{remote}/{branch}", cancellationToken) is not null;

    public async Task CreateAsync(string branch, string startPoint, CancellationToken cancellationToken)
    {
        using var lease = await context.LockAsync(cancellationToken);
        if (await BranchHeadAsync(context, branch, cancellationToken) is not null)
        {
            throw new GitBranchExistsException(branch);
        }

        var commit = await GitRevisions.ResolveRequiredAsync(context, startPoint, cancellationToken);
        if (context.Transaction is { } transaction)
        {
            await GitPendingRefs.CreateAsync(context, transaction, branch, commit, cancellationToken);
            return;
        }

        await context.ExecuteAsync(GitCommand.UpdateRef, ["update-ref", $"refs/heads/{branch}", commit, ""], cancellationToken);
    }

    public async Task DeleteAsync(string branch, bool force, CancellationToken cancellationToken)
    {
        if (context.Transaction is not null)
        {
            throw new GitCommandNotTransactionalException(GitCommand.BranchDelete);
        }

        using var lease = await context.LockAsync(cancellationToken);
        if (await BranchHeadAsync(context, branch, cancellationToken) is null)
        {
            return;
        }

        await context.ExecuteAsync(GitCommand.BranchDelete, ["branch", force ? "-D" : "-d", branch], cancellationToken);
    }

    public static Task<string?> BranchHeadAsync(GitContext context, string branch, CancellationToken cancellationToken) =>
        GitRevisions.ResolveCommitAsync(context, $"refs/heads/{branch}", cancellationToken);
}
