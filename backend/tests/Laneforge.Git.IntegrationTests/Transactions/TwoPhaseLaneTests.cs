namespace Laneforge.Git.IntegrationTests.Transactions;

public sealed class TwoPhaseLaneTests : TransactionTestBase
{
    [Fact]
    public async Task Prepare_keeps_branch_invisible_and_worktree_staged()
    {
        var journal = new RecordingGitJournal();

        await PrepareLaneAsync(journal);

        GitAssertions.HaveBranch(Repository, "feature", expected: false);
        Repository.Git(null, "for-each-ref", "--format=%(refname)", "refs/laneforge/").Trim().Should().Be($"refs/laneforge/pending/{journal.Operation}/feature");
        Directory.Exists(LanePath).Should().BeFalse();
        var list = Repository.Git(null, "worktree", "list", "--porcelain");
        list.Should().Contain($"locked laneforge:{journal.Operation}").And.Contain("detached");
        journal.Entries.Select(entry => (entry.Command, entry.Phase)).Should().Equal(
            (GitCommand.UpdateRef, GitJournalPhase.Undo),
            (GitCommand.UpdateRef, GitJournalPhase.Finalize),
            (GitCommand.WorktreeAdd, GitJournalPhase.Undo),
            (GitCommand.WorktreeAdd, GitJournalPhase.Finalize));
    }

    [Fact]
    public async Task Finalize_publishes_branch_and_worktree()
    {
        var journal = new RecordingGitJournal();
        await PrepareLaneAsync(journal);

        await FinalizeAllAsync(Git, journal);

        GitAssertions.HaveBranch(Repository, "feature");
        GitAssertions.HaveWorktreeAt(Repository, LanePath, "feature");
        GitAssertions.HaveNoPendingRefs(Repository);
        GitAssertions.HaveNoStagingFolders(Repository);
        Repository.Git(null, "worktree", "list", "--porcelain").Should().NotContain("locked");
    }

    [Fact]
    public async Task Cross_volume_fallback_uses_sibling_staging_folder()
    {
        var journal = new RecordingGitJournal();
        GitStagingSeam.SimulateCrossVolume = true;
        try
        {
            await PrepareLaneAsync(journal);
        }
        finally
        {
            GitStagingSeam.SimulateCrossVolume = false;
        }

        Directory.Exists(Path.Combine(Path.GetDirectoryName(LanePath)!, ".laneforge-staging")).Should().BeTrue();
        await FinalizeAllAsync(Git, journal);
        GitAssertions.HaveWorktreeAt(Repository, LanePath, "feature");
        GitAssertions.HaveNoStagingFolders(Repository);
    }

    [Fact]
    public async Task Branch_create_in_a_transaction_publishes_at_finalize()
    {
        var journal = new RecordingGitJournal();

        await Git.BeginTransaction(journal).In(Repository.Path).Branch.CreateAsync("feature", "main", Token);

        GitAssertions.HaveBranch(Repository, "feature", expected: false);
        await FinalizeAllAsync(Git, journal);
        GitAssertions.HaveBranch(Repository, "feature");
        GitAssertions.HaveNoPendingRefs(Repository);
    }
}
