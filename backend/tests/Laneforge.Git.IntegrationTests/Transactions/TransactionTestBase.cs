namespace Laneforge.Git.IntegrationTests.Transactions;

public abstract class TransactionTestBase : GitTestBase
{
    protected string LanePath => Path.Combine(Repository.RootPath, "lanes", "feature");

    protected static async Task UndoAllAsync(IGit git, RecordingGitJournal journal)
    {
        foreach (var entry in journal.UndoEntries.Reverse())
        {
            await git.UndoAsync(entry, Token);
        }
    }

    protected static async Task FinalizeAllAsync(IGit git, RecordingGitJournal journal)
    {
        foreach (var entry in journal.FinalizeEntries)
        {
            await git.FinalizeAsync(entry, Token);
        }
    }

    protected Task<GitWorktree> PrepareLaneAsync(IGitJournal journal) =>
        Git.BeginTransaction(journal).In(Repository.Path).Worktree.AddAsync(new GitWorktreeAdd(LanePath, "feature", "main"), Token);

    protected void ShouldBeInitialState(int worktrees = 1)
    {
        GitAssertions.HaveBranch(Repository, "feature", expected: false);
        GitAssertions.HaveNoPendingRefs(Repository);
        GitAssertions.HaveNoStagingFolders(Repository);
        Repository.Git(null, "worktree", "list", "--porcelain").Split("\n\n", StringSplitOptions.RemoveEmptyEntries).Should().HaveCount(worktrees);
        Directory.Exists(LanePath).Should().BeFalse();
    }
}
