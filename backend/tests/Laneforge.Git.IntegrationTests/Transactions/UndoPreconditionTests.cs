namespace Laneforge.Git.IntegrationTests.Transactions;

public sealed class UndoPreconditionTests : TransactionTestBase
{
    [Fact]
    public async Task Commit_undo_blocked_when_head_moved()
    {
        var journal = new RecordingGitJournal();
        Repository.WriteFile("a.txt", "a\n");
        await Git.BeginTransaction(journal).In(Repository.Path).CommitAsync(new GitCommitRequest("Tx", []), Token);
        Repository.WriteFile("b.txt", "b\n").CommitAll("Foreign");

        var act = () => Git.UndoAsync(journal.UndoEntries.Single(), Token);

        await act.Should().ThrowAsync<GitUndoBlockedException>();
        journal.Entries.Should().HaveCount(1);
    }

    [Fact]
    public async Task Pending_ref_undo_blocked_when_moved()
    {
        var journal = new RecordingGitJournal();
        await Git.BeginTransaction(journal).In(Repository.Path).Branch.CreateAsync("feature", "main", Token);
        var initial = Repository.Head();
        Repository.WriteFile("b.txt", "b\n").CommitAll("Move");
        Repository.Git(null, "update-ref", $"refs/laneforge/pending/{journal.Operation}/feature", Repository.Head(), initial);

        var act = () => Git.UndoAsync(journal.UndoEntries.Single(), Token);

        await act.Should().ThrowAsync<GitUndoBlockedException>();
    }

    [Fact]
    public async Task Staged_worktree_undo_blocked_when_lock_reason_differs()
    {
        var journal = new RecordingGitJournal();
        await PrepareLaneAsync(journal);
        var staged = Repository.Git(null, "worktree", "list", "--porcelain").Split("\n\n")[1].Split('\n')[0]["worktree ".Length..];
        Repository.Git(null, "worktree", "unlock", staged);
        Repository.Git(null, "worktree", "lock", "--reason", "someone else", staged);

        var act = () => Git.UndoAsync(journal.UndoEntries.Last(), Token);

        await act.Should().ThrowAsync<GitUndoBlockedException>();
    }

    [Fact]
    public async Task Stash_undo_blocked_when_foreign_stash_on_top()
    {
        var journal = new RecordingGitJournal();
        Repository.WriteFile("README.md", "changed\n");
        await Git.BeginTransaction(journal).In(Repository.Path).Stash.PushAsync("laneforge tx", Token);
        Repository.WithStash("foreign");

        var act = () => Git.UndoAsync(journal.UndoEntries.Single(), Token);

        await act.Should().ThrowAsync<GitUndoBlockedException>();
    }

    [Fact]
    public async Task Finalize_blocked_when_branch_name_taken()
    {
        var journal = new RecordingGitJournal();
        await PrepareLaneAsync(journal);
        Repository.WriteFile("b.txt", "b\n").CommitAll("Other");
        Repository.CreateBranch("feature");

        var act = () => Git.FinalizeAsync(journal.FinalizeEntries[0], Token);

        await act.Should().ThrowAsync<GitFinalizeBlockedException>();
    }
}
