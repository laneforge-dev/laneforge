namespace Laneforge.Git.Transactions;

[SingletonService]
internal sealed class GitUndoer(GitServices services, GitStepCommands steps, GitPostconditions postconditions) : GitUndoHandlers
{
    protected override async Task UndoInitAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        var data = GitJournalEntries.Read<InitUndo>(entry);
        if (!Directory.Exists(data.GitDirectory))
        {
            steps.Undone(entry, "already-done");
            return;
        }

        var context = steps.Context(data.Path);
        var commits = await steps.CountCommitsAsync(context, cancellationToken);
        if (commits > 1 || (commits == 1 && !await steps.HeadSubjectIsAsync(context, data.InitialCommitMessage, cancellationToken)))
        {
            throw steps.UndoBlocked(entry, GitBlockReason.ForeignCommits, "The repository has commits that Laneforge did not create.");
        }

        GitFileSystem.DeleteDirectory(data.GitDirectory);
        services.Directories.Forget(data.Path);
        steps.Undone(entry, "ok");
    }

    protected override async Task UndoCommitAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        var data = GitJournalEntries.Read<CommitUndo>(entry);
        var context = steps.Context(data.WorktreePath);
        using var lease = await context.LockAsync(cancellationToken);
        var head = await GitRevisions.HeadAsync(context, cancellationToken);
        if (head == data.PreviousHead)
        {
            steps.Undone(entry, "already-done");
            return;
        }

        var parents = head is null ? [] : await steps.ParentsAsync(context, head, cancellationToken);
        if (data.PreviousHead is null || parents is not [var parent] || parent != data.PreviousHead)
        {
            throw steps.UndoBlocked(entry, GitBlockReason.HeadMoved, "HEAD moved past the Laneforge commit.");
        }

        await steps.RunAsync(context, GitCommand.Reset, ["reset", "--quiet", "--soft", data.PreviousHead], cancellationToken);
        steps.Undone(entry, "ok");
    }

    protected override async Task UndoMergeAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        var data = GitJournalEntries.Read<MergeUndo>(entry);
        var context = steps.Context(data.WorktreePath);
        using var lease = await context.LockAsync(cancellationToken);
        if (await GitStatusReader.OperationAsync(context, cancellationToken) == GitOperationKind.Merge)
        {
            await steps.RunAsync(context, GitCommand.MergeAbort, ["merge", "--abort"], cancellationToken);
        }

        var head = await GitRevisions.HeadAsync(context, cancellationToken);
        if (head == data.PreviousHead)
        {
            steps.Undone(entry, "already-done");
            return;
        }

        var parents = head is null ? [] : await steps.ParentsAsync(context, head, cancellationToken);
        var isOurMerge = parents is [var first, var second] && first == data.PreviousHead && second == data.MergedCommit;
        var isOurFastForward = head == data.MergedCommit;
        if (data.PreviousHead is null || (!isOurMerge && !isOurFastForward))
        {
            throw steps.UndoBlocked(entry, GitBlockReason.HeadMoved, "HEAD is no longer the Laneforge merge commit.");
        }

        await steps.RunAsync(context, GitCommand.Reset, ["reset", "--quiet", "--merge", data.PreviousHead], cancellationToken);
        steps.Undone(entry, "ok");
    }

    protected override async Task UndoStashPushAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        var data = GitJournalEntries.Read<StashPushUndo>(entry);
        var context = steps.Context(data.WorktreePath);
        using var lease = await context.LockAsync(cancellationToken);
        var top = await steps.TopStashAsync(context, cancellationToken);
        if (top is null || top.Commit == data.PreviousTop)
        {
            steps.Undone(entry, "already-done");
            return;
        }

        if (!top.Message.EndsWith(data.Message, StringComparison.Ordinal))
        {
            throw steps.UndoBlocked(entry, GitBlockReason.ForeignStash, "The newest stash entry was not created by Laneforge.");
        }

        await steps.RunAsync(context, GitCommand.StashPop, ["stash", "pop", "--quiet", "--index", top.Reference], cancellationToken);
        steps.Undone(entry, "ok");
    }

    protected override async Task UndoUpdateRefAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        var data = GitJournalEntries.Read<PendingRefUndo>(entry);
        var context = steps.Context(data.RepositoryPath);
        using var lease = await context.LockAsync(cancellationToken);
        var current = await steps.RevParseAsync(context, data.Reference, cancellationToken);
        if (current is null)
        {
            steps.Undone(entry, "already-done");
            return;
        }

        if (current != data.Commit)
        {
            throw steps.UndoBlocked(entry, GitBlockReason.PendingReferenceMoved, "The pending reference points to a different commit.");
        }

        await steps.RunAsync(context, GitCommand.UpdateRef, ["update-ref", "-d", data.Reference, data.Commit], cancellationToken);
        await postconditions.ReferenceAbsentAsync(entry, context, data.Reference, cancellationToken);
        steps.Undone(entry, "ok");
    }

    protected override async Task UndoWorktreeAddAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        var data = GitJournalEntries.Read<StagedWorktreeUndo>(entry);
        var context = steps.Context(data.RepositoryPath);
        using var lease = await context.LockAsync(cancellationToken);
        var registered = await steps.FindWorktreeAsync(context, data.StagingPath, cancellationToken);
        if (registered is not null)
        {
            if (registered.LockReason != data.LockReason)
            {
                throw steps.UndoBlocked(entry, GitBlockReason.WorktreeNotLocked, "The staged worktree is not locked by this operation.");
            }

            await steps.RunAsync(context, GitCommand.WorktreeRemove, ["worktree", "remove", "--force", "--force", data.StagingPath], cancellationToken);
        }
        else if (!Directory.Exists(data.StagingPath))
        {
            await steps.RunAsync(context, GitCommand.WorktreePrune, ["worktree", "prune"], cancellationToken);
            GitStaging.DeleteOperationFolder(data.StagingPath);
            steps.Undone(entry, "already-done");
            return;
        }

        GitStaging.DeleteOperationFolder(data.StagingPath);
        await steps.RunAsync(context, GitCommand.WorktreePrune, ["worktree", "prune"], cancellationToken);
        await postconditions.WorktreeAbsentAsync(entry, context, data.StagingPath, cancellationToken);
        steps.Undone(entry, "ok");
    }
}
