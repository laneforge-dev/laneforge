namespace Laneforge.Git.IntegrationTests.Transactions;

public sealed class CrashRecoveryTests : TransactionTestBase
{
    public static TheoryData<int> Boundaries => [0, 1, 2, 3];

    [Theory]
    [MemberData(nameof(Boundaries))]
    public async Task Crash_after_prepare_entry_rolls_back(int boundary)
    {
        var journal = FaultingGitJournal.CrashAfterEntry(boundary);

        var act = () => PrepareLaneAsync(journal);
        await act.Should().ThrowAsync<SimulatedCrashException>();

        using var recovery = new GitHarness();
        await UndoAllAsync(recovery.Git, journal);
        ShouldBeInitialState();
    }

    [Theory]
    [MemberData(nameof(Boundaries))]
    public async Task Failed_journal_write_rolls_back(int boundary)
    {
        var journal = FaultingGitJournal.FailBeforeEntry(boundary);

        var act = () => PrepareLaneAsync(journal);
        await act.Should().ThrowAsync<SimulatedCrashException>();

        using var recovery = new GitHarness();
        await UndoAllAsync(recovery.Git, journal);
        ShouldBeInitialState();
    }

    [Fact]
    public async Task Finalize_completes_after_branch_was_published_by_hand()
    {
        var journal = new RecordingGitJournal();
        await PrepareLaneAsync(journal);
        Repository.Git(null, "update-ref", "refs/heads/feature", Repository.Head());

        using var recovery = new GitHarness();
        await FinalizeAllAsync(recovery.Git, journal);

        GitAssertions.HaveWorktreeAt(Repository, LanePath, "feature");
        GitAssertions.HaveNoPendingRefs(Repository);
    }

    [Fact]
    public async Task Finalize_completes_after_switch_and_unlock_by_hand()
    {
        var journal = new RecordingGitJournal();
        await PrepareLaneAsync(journal);
        await Git.FinalizeAsync(journal.FinalizeEntries[0], Token);
        var staged = Repository.Git(null, "worktree", "list", "--porcelain").Split("\n\n")[1].Split('\n')[0]["worktree ".Length..];
        Repository.Git(staged, "switch", "--quiet", "feature");
        Repository.Git(null, "worktree", "unlock", staged);

        using var recovery = new GitHarness();
        await recovery.Git.FinalizeAsync(journal.FinalizeEntries[1], Token);

        GitAssertions.HaveWorktreeAt(Repository, LanePath, "feature");
        GitAssertions.HaveNoStagingFolders(Repository);
    }

    [Fact]
    public async Task Partial_staging_folder_is_removed_by_undo()
    {
        var journal = FaultingGitJournal.CrashAfterEntry(2);
        await ((Func<Task>)(() => PrepareLaneAsync(journal))).Should().ThrowAsync<SimulatedCrashException>();
        var common = Path.GetFullPath(Path.Combine(Repository.Path, ".git"));
        var staging = Path.Combine(common, "laneforge", "staging", journal.Operation.ToString(), "feature");
        Directory.CreateDirectory(staging);
        File.WriteAllText(Path.Combine(staging, "partial.txt"), "x");

        await UndoAllAsync(Git, journal);

        Directory.Exists(staging).Should().BeFalse();
        ShouldBeInitialState();
    }
}
