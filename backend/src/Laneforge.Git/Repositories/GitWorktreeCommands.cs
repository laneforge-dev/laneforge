namespace Laneforge.Git.Repositories;

internal sealed class GitWorktreeCommands(GitContext context) : IGitWorktrees
{
    public Task<IReadOnlyList<GitWorktree>> ListAsync(CancellationToken cancellationToken) =>
        context.ReadAsync<WorktreeListParser, IReadOnlyList<GitWorktree>>(GitCommand.WorktreeList, GitArguments.WorktreeList, cancellationToken);

    public async Task<GitWorktree> AddAsync(GitWorktreeAdd request, CancellationToken cancellationToken)
    {
        using var lease = await context.LockAsync(cancellationToken);
        var startCommit = await GitRevisions.ResolveRequiredAsync(context, request.StartPoint, cancellationToken);
        if (await GitBranchCommands.BranchHeadAsync(context, request.Branch, cancellationToken) is not null)
        {
            throw new GitBranchExistsException(request.Branch);
        }

        if (context.Transaction is { } transaction)
        {
            await AddStagedAsync(transaction, request, startCommit, cancellationToken);
        }
        else
        {
            await AddDirectAsync(request, startCommit, cancellationToken);
        }

        return new GitWorktree(context.Services.PathRules.Normalize(request.Path), startCommit, request.Branch, false, false, false, false, null);
    }

    public async Task RemoveAsync(string path, bool force, CancellationToken cancellationToken)
    {
        if (context.Transaction is not null)
        {
            throw new GitCommandNotTransactionalException(GitCommand.WorktreeRemove);
        }

        using var lease = await context.LockAsync(cancellationToken);
        if (!await IsRegisteredAsync(path, cancellationToken))
        {
            await PruneAsync(cancellationToken);
            return;
        }

        string[] arguments = force ? ["worktree", "remove", "--force", path] : ["worktree", "remove", path];
        var delays = context.Services.Platform.WorktreeRemoveRetryDelays;
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                await context.ExecuteAsync(GitCommand.WorktreeRemove, arguments, cancellationToken);
                context.Services.Directories.Forget(path);
                return;
            }
            catch (GitCommandException exception) when (attempt < delays.Count && GitErrors.IsTransientWorktreeRemoval(exception.StandardError))
            {
                await Task.Delay(delays[attempt], context.Services.Time, cancellationToken);
            }
        }
    }

    public Task PruneAsync(CancellationToken cancellationToken) =>
        context.ExecuteAsync(GitCommand.WorktreePrune, ["worktree", "prune"], cancellationToken);

    private async Task<bool> IsRegisteredAsync(string path, CancellationToken cancellationToken)
    {
        foreach (var worktree in await ListAsync(cancellationToken))
        {
            if (context.Services.PathRules.AreSame(worktree.Path, path))
            {
                return true;
            }
        }

        return false;
    }

    private async Task AddStagedAsync(GitTransaction transaction, GitWorktreeAdd request, string startCommit, CancellationToken cancellationToken)
    {
        var pending = await GitPendingRefs.CreateAsync(context, transaction, request.Branch, startCommit, cancellationToken);
        var directories = await context.Services.Directories.ResolveAsync(context.Path, cancellationToken);
        var staging = GitStaging.Choose(directories.CommonDirectory, request.Path, transaction.Operation);
        var lockReason = GitStaging.LockReason(transaction.Operation);
        await context.ExecuteAsync(
            GitInvocation.Of(GitCommand.WorktreeAdd, context.Path, ["worktree", "add", "--quiet", "--lock", "--reason", lockReason, "--detach", staging, pending]),
            new StagedWorktreeUndo(context.Path, staging, lockReason),
            new StagedWorktreeFinalize(context.Path, staging, request.Path, request.Branch, lockReason),
            cancellationToken);
    }

    private Task AddDirectAsync(GitWorktreeAdd request, string startCommit, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(request.Path))!);
        return context.ExecuteAsync(GitCommand.WorktreeAdd, ["worktree", "add", "--quiet", "-b", request.Branch, request.Path, startCommit], cancellationToken);
    }
}
