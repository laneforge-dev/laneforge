namespace Laneforge.Git.IntegrationTests.Transactions;

public sealed class UndoIdempotencyTests : TransactionTestBase
{
    [Fact]
    public async Task Lane_undo_twice_is_a_no_op()
    {
        var journal = new RecordingGitJournal();
        await PrepareLaneAsync(journal);

        await UndoAllAsync(Git, journal);
        await UndoAllAsync(Git, journal);

        ShouldBeInitialState();
    }

    [Fact]
    public async Task Finalize_twice_is_a_no_op()
    {
        var journal = new RecordingGitJournal();
        await PrepareLaneAsync(journal);

        await FinalizeAllAsync(Git, journal);
        await FinalizeAllAsync(Git, journal);

        GitAssertions.HaveWorktreeAt(Repository, LanePath, "feature");
    }

    [Fact]
    public async Task Commit_undo_twice()
    {
        var journal = new RecordingGitJournal();
        var head = Repository.Head();
        Repository.WriteFile("a.txt", "a\n");
        await Git.BeginTransaction(journal).In(Repository.Path).CommitAsync(new GitCommitRequest("Tx commit", []), Token);

        await UndoAllAsync(Git, journal);
        await UndoAllAsync(Git, journal);

        Repository.Head().Should().Be(head);
        Repository.Git(null, "diff", "--cached", "--name-only").Trim().Should().Be("a.txt");
    }

    [Fact]
    public async Task Stash_undo_twice()
    {
        var journal = new RecordingGitJournal();
        Repository.WriteFile("README.md", "changed\n");
        await Git.BeginTransaction(journal).In(Repository.Path).Stash.PushAsync("laneforge tx", Token);

        await UndoAllAsync(Git, journal);
        await UndoAllAsync(Git, journal);

        File.ReadAllText(Path.Combine(Repository.Path, "README.md")).Should().Be("changed\n");
        Repository.Git(null, "stash", "list").Trim().Should().BeEmpty();
    }

    [Fact]
    public async Task Undo_of_never_run_step_is_a_no_op()
    {
        var journal = FaultingGitJournal.CrashAfterEntry(0);
        Repository.WriteFile("a.txt", "a\n");
        var head = Repository.Head();

        var act = () => Git.BeginTransaction(journal).In(Repository.Path).CommitAsync(new GitCommitRequest("Never", []), Token);
        await act.Should().ThrowAsync<SimulatedCrashException>();
        await UndoAllAsync(Git, journal);

        Repository.Head().Should().Be(head);
    }
}
