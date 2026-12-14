namespace Laneforge.Git.IntegrationTests.Transactions;

public sealed class InitTests : TransactionTestBase
{
    private string NewFolder(string name)
    {
        var folder = Path.Combine(Path.GetTempPath(), "laneforge-tests", "init-" + Guid.NewGuid().ToString("N"), name);
        Directory.CreateDirectory(folder);
        return folder;
    }

    [Fact]
    public async Task Init_commits_everything_once()
    {
        var folder = NewFolder("project");
        File.WriteAllText(Path.Combine(folder, "a.txt"), "a\n");

        var result = await Git.BeginTransaction(new RecordingGitJournal()).InitAsync(folder, "Initial commit", Token);

        result.HeadCommit.Should().NotBeEmpty();
        (await Git.In(folder).LogAsync(new GitLogRange(result.HeadCommit, result.HeadCommit, 10), Token)).Should().BeEmpty();
        (await Git.In(folder).Stash.ListAsync(false, Token)).Should().BeEmpty();
        (await Git.In(folder).StatusAsync(new GitStatusOptions(null), Token)).Uncommitted.Should().BeEmpty();
    }

    [Fact]
    public async Task Empty_folder_gets_an_empty_commit()
    {
        var result = await Git.BeginTransaction(new RecordingGitJournal()).InitAsync(NewFolder("empty"), "Initial commit", Token);

        result.HeadCommit.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Already_a_repository_is_rejected()
    {
        var act = () => Git.BeginTransaction(new RecordingGitJournal()).InitAsync(Repository.Path, "x", Token);
        var nested = Path.Combine(Repository.Path, "child");
        Directory.CreateDirectory(nested);
        var actNested = () => Git.BeginTransaction(new RecordingGitJournal()).InitAsync(nested, "x", Token);

        await act.Should().ThrowAsync<RepositoryAlreadyGitException>();
        await actNested.Should().ThrowAsync<RepositoryAlreadyGitException>();
    }

    [Fact]
    public async Task Rollback_deletes_git_folder()
    {
        var folder = NewFolder("rollback");
        var journal = new RecordingGitJournal();
        await Git.BeginTransaction(journal).InitAsync(folder, "Initial commit", Token);

        await UndoAllAsync(Git, journal);

        Directory.Exists(Path.Combine(folder, ".git")).Should().BeFalse();
    }

    [Fact]
    public async Task Undo_blocked_with_extra_commits()
    {
        var folder = NewFolder("blocked");
        var journal = new RecordingGitJournal();
        await Git.BeginTransaction(journal).InitAsync(folder, "Initial commit", Token);
        File.WriteAllText(Path.Combine(folder, "b.txt"), "b\n");
        await Git.In(folder).CommitAsync(new GitCommitRequest("Extra", []), Token);

        var act = () => Git.UndoAsync(journal.UndoEntries.Single(), Token);

        await act.Should().ThrowAsync<GitUndoBlockedException>();
    }
}
