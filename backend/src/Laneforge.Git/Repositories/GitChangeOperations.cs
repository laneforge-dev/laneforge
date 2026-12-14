namespace Laneforge.Git.Repositories;

internal static class GitChangeOperations
{
    private static readonly string[] AddAll = ["add", "--all"];

    public static async Task<GitCommitted> CommitAsync(GitContext context, GitCommitRequest request, CancellationToken cancellationToken)
    {
        GitPathspec.EnsureInside(context.Services.PathRules, context.Path, request.Paths);
        using var lease = await context.LockAsync(cancellationToken);
        await GitMergeOperations.EnsureNoOperationAsync(context, cancellationToken);
        var head = await GitRevisions.HeadAsync(context, cancellationToken);
        var undo = new CommitUndo(context.Path, head);
        if (request.Paths.Count == 0)
        {
            await context.ExecuteAsync(GitCommand.Add, AddAll, cancellationToken);
            using var message = GitInput.Text(context.Services.BufferPool, request.Message);
            await CommitOrRestoreAsync(
                context,
                GitInvocation.Of(GitCommand.Commit, context.Path, ["commit", "--quiet", "--cleanup=strip", "--file=-"]).WithInput(message.Written),
                undo,
                GitInvocation.Of(GitCommand.Restore, context.Path, ["restore", "--staged", "."]),
                cancellationToken);
        }
        else
        {
            using var pathspec = GitInput.Paths(context.Services.BufferPool, request.Paths);
            await context.ExecuteAsync(
                GitInvocation.Of(GitCommand.Add, context.Path, ["add", "--all", "--pathspec-from-file=-", "--pathspec-file-nul"]).WithInput(pathspec.Written),
                null,
                null,
                cancellationToken);
            await CommitOrRestoreAsync(
                context,
                GitInvocation.Of(GitCommand.Commit, context.Path, ["commit", "--quiet", "--cleanup=strip", "-m", request.Message.Trim(), "--pathspec-from-file=-", "--pathspec-file-nul"]).WithInput(pathspec.Written),
                undo,
                GitInvocation.Of(GitCommand.Restore, context.Path, ["restore", "--staged", "--pathspec-from-file=-", "--pathspec-file-nul"]).WithInput(pathspec.Written),
                cancellationToken);
        }

        return new GitCommitted(await GitRevisions.HeadAsync(context, cancellationToken) ?? string.Empty);
    }

    public static async Task RestoreAsync(GitContext context, IReadOnlyList<string> paths, CancellationToken cancellationToken)
    {
        if (paths.Count == 0)
        {
            return;
        }

        GitPathspec.EnsureInside(context.Services.PathRules, context.Path, paths);
        using var lease = await context.LockAsync(cancellationToken);
        await GitMergeOperations.EnsureNoOperationAsync(context, cancellationToken);
        var split = await TrackedAsync(context, paths, cancellationToken);
        if (split.Tracked.Count > 0)
        {
            using var pathspec = GitInput.Paths(context.Services.BufferPool, split.Tracked);
            await context.ExecuteAsync(
                GitInvocation.Of(GitCommand.Restore, context.Path, ["restore", "--source=HEAD", "--staged", "--worktree", "--pathspec-from-file=-", "--pathspec-file-nul"]).WithInput(pathspec.Written),
                null,
                null,
                cancellationToken);
        }

        if (split.Untracked.Count > 0)
        {
            using var pathspec = GitInput.Paths(context.Services.BufferPool, split.Untracked);
            await context.ExecuteAsync(
                GitInvocation.Of(GitCommand.RemoveCached, context.Path, ["rm", "--cached", "--quiet", "--ignore-unmatch", "-r", "--pathspec-from-file=-", "--pathspec-file-nul"]).WithInput(pathspec.Written),
                null,
                null,
                cancellationToken);
            GitPathspec.DeleteFiles(context.Path, split.Untracked);
        }
    }

    private static async Task CommitOrRestoreAsync(GitContext context, GitInvocation commit, CommitUndo undo, GitInvocation restore, CancellationToken cancellationToken)
    {
        try
        {
            await context.ExecuteAsync(commit, undo, null, cancellationToken);
        }
        catch (LaneforgeException) when (undo.PreviousHead is not null)
        {
            await context.ExecuteAsync(restore, null, null, CancellationToken.None);
            throw;
        }
    }

    private static async Task<TrackedSplit> TrackedAsync(GitContext context, IReadOnlyList<string> paths, CancellationToken cancellationToken)
    {
        using var input = GitInput.Objects(context.Services.BufferPool, "HEAD", paths);
        var objects = await context.ParseAsync<CatFileBatchParser, IReadOnlyList<CatFileObject>>(
            GitInvocation.Of(GitCommand.CatFile, context.Path, ["cat-file", "--batch-check", "-z"]).WithInput(input.Written),
            cancellationToken);
        List<string> tracked = [];
        List<string> untracked = [];
        for (var index = 0; index < paths.Count; index++)
        {
            if (index < objects.Count && !objects[index].Missing)
            {
                tracked.Add(paths[index]);
            }
            else
            {
                untracked.Add(paths[index]);
            }
        }

        return new TrackedSplit(tracked, untracked);
    }
}
