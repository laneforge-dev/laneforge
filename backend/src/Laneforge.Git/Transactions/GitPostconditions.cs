namespace Laneforge.Git.Transactions;

[SingletonService]
internal sealed class GitPostconditions(GitStepCommands steps)
{
    public async Task ReferenceAbsentAsync(GitJournalEntry entry, GitContext context, string reference, CancellationToken cancellationToken)
    {
        if (await steps.RevParseAsync(context, reference, cancellationToken) is { } commit)
        {
            throw steps.UndoBlocked(
                entry,
                GitBlockReason.ReferenceExists,
                $"Reference '{reference}' still points to {commit}.",
                new ErrorValues { { "reference", reference }, { "commit", commit } });
        }
    }

    public async Task WorktreeAbsentAsync(GitJournalEntry entry, GitContext context, string path, CancellationToken cancellationToken)
    {
        if (await steps.FindWorktreeAsync(context, path, cancellationToken) is not null || Directory.Exists(path))
        {
            throw steps.UndoBlocked(entry, GitBlockReason.WorktreeExists, $"Worktree '{path}' still exists.", new ErrorValues { { "path", path } });
        }
    }

    public async Task BranchPublishedAsync(GitJournalEntry entry, GitContext context, string branch, string commit, string pendingReference, CancellationToken cancellationToken)
    {
        var head = await steps.RevParseAsync(context, $"refs/heads/{branch}", cancellationToken);
        var pending = await steps.RevParseAsync(context, pendingReference, cancellationToken);
        if (head != commit || pending is not null)
        {
            throw steps.FinalizeBlocked(
                entry,
                GitBlockReason.BranchMoved,
                $"Branch '{branch}' points to {head ?? "nothing"} and the pending reference to {pending ?? "nothing"}.",
                new ErrorValues { { "branch", branch }, { "head", head }, { "pending", pending } });
        }
    }

    public async Task WorktreePublishedAsync(GitJournalEntry entry, GitContext context, string path, string branch, CancellationToken cancellationToken)
    {
        var worktree = await steps.FindWorktreeAsync(context, path, cancellationToken);
        if (worktree is null || worktree.Branch != branch || worktree.IsLocked)
        {
            throw steps.FinalizeBlocked(
                entry,
                worktree is null ? GitBlockReason.WorktreeMissing : GitBlockReason.WorktreeNotPublished,
                worktree is null
                    ? $"Worktree '{path}' is not registered."
                    : $"Worktree '{path}' is on '{worktree.Branch ?? "detached HEAD"}' and {(worktree.IsLocked ? "locked" : "unlocked")}.",
                new ErrorValues { { "path", path }, { "branch", worktree?.Branch } });
        }
    }
}
