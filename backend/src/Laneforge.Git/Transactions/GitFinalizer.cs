namespace Laneforge.Git.Transactions;

[SingletonService]
internal sealed class GitFinalizer(GitServices services, GitStepCommands steps, GitPostconditions postconditions) : GitFinalizeHandlers
{
    private static readonly string[] RefTransaction = ["update-ref", "--stdin", "-z"];

    protected override async Task FinalizeUpdateRefAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        var data = GitJournalEntries.Read<PublishBranchFinalize>(entry);
        var context = steps.Context(data.RepositoryPath);
        using var lease = await context.LockAsync(cancellationToken);
        var branchHead = await steps.RevParseAsync(context, $"refs/heads/{data.Branch}", cancellationToken);
        var pending = await steps.RevParseAsync(context, data.PendingReference, cancellationToken);
        if (branchHead == data.Commit && pending is null)
        {
            steps.Finalized(entry, "already-done");
            return;
        }

        if (branchHead is not null && branchHead != data.Commit)
        {
            throw steps.FinalizeBlocked(
                entry,
                GitBlockReason.BranchMoved,
                $"Branch '{data.Branch}' already points to another commit.",
                new ErrorValues { { "branch", data.Branch } });
        }

        using var script = GitInput.UpdateRefScript(services.BufferPool, data.Branch, data.PendingReference, data.Commit, branchHead is null, pending is not null);
        await context.ExecuteAsync(
            GitInvocation.Of(GitCommand.UpdateRef, context.Path, RefTransaction).WithInput(script.Written),
            null,
            null,
            cancellationToken);
        await postconditions.BranchPublishedAsync(entry, context, data.Branch, data.Commit, data.PendingReference, cancellationToken);
        steps.Finalized(entry, "ok");
    }

    protected override async Task FinalizeWorktreeAddAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        var data = GitJournalEntries.Read<StagedWorktreeFinalize>(entry);
        var context = steps.Context(data.RepositoryPath);
        using var lease = await context.LockAsync(cancellationToken);
        var applied = false;
        var current = await steps.FindWorktreeAsync(context, data.FinalPath, cancellationToken)
                      ?? await steps.FindWorktreeAsync(context, data.StagingPath, cancellationToken)
                      ?? throw steps.FinalizeBlocked(entry, GitBlockReason.WorktreeMissing, "The staged worktree is missing.");
        if (current.Branch != data.Branch)
        {
            await steps.RunAsync(context.At(current.Path), GitCommand.Switch, ["switch", "--quiet", "--no-guess", data.Branch], cancellationToken);
            applied = true;
        }

        if (current.IsLocked && current.LockReason == data.LockReason)
        {
            await steps.RunAsync(context, GitCommand.WorktreeUnlock, ["worktree", "unlock", current.Path], cancellationToken);
            applied = true;
        }

        if (!services.PathRules.AreSame(current.Path, data.FinalPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(data.FinalPath))!);
            await steps.RunAsync(context, GitCommand.WorktreeMove, ["worktree", "move", current.Path, data.FinalPath], cancellationToken);
            services.Directories.Forget(current.Path);
            applied = true;
        }

        if (Directory.Exists(Path.GetDirectoryName(data.StagingPath)))
        {
            GitStaging.DeleteOperationFolder(data.StagingPath);
        }

        await postconditions.WorktreePublishedAsync(entry, context, data.FinalPath, data.Branch, cancellationToken);
        steps.Finalized(entry, applied ? "ok" : "already-done");
    }
}
