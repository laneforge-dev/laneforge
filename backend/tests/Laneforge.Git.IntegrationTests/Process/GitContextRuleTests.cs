namespace Laneforge.Git.IntegrationTests.Process;

public sealed class GitContextRuleTests : GitTestBase
{
    [Fact]
    public async Task Undo_entry_is_written_before_the_process_runs()
    {
        Repository.WriteFile("a.txt", "a\n");
        var head = Repository.Head();
        var journal = FaultingGitJournal.FailBeforeEntry(0);

        var act = () => Git.BeginTransaction(journal).In(Repository.Path).CommitAsync(new GitCommitRequest("x", []), Token);

        await act.Should().ThrowAsync<SimulatedCrashException>();
        Repository.Head().Should().Be(head);
        journal.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Finalize_entry_only_after_success()
    {
        var journal = new RecordingGitJournal();
        Repository.Git(null, "update-ref", "refs/laneforge/pending/blocker", Repository.Head());
        var tx = Git.BeginTransaction(journal).In(Repository.Path);
        Repository.CreateBranch("feature");

        var act = () => tx.Branch.CreateAsync("feature", "main", Token);

        await act.Should().ThrowAsync<GitBranchExistsException>();
        journal.FinalizeEntries.Should().BeEmpty();
    }

    [Fact]
    public async Task Not_possible_commands_throw_inside_a_transaction()
    {
        var tx = Git.BeginTransaction(new RecordingGitJournal()).In(Repository.Path);
        Repository.CreateBranch("gone");

        await ((Func<Task>)(() => tx.Branch.DeleteAsync("gone", false, Token))).Should().ThrowAsync<GitCommandNotTransactionalException>();
        await ((Func<Task>)(() => tx.PushAsync(new GitPushRequest("origin", ["main"]), Token))).Should().ThrowAsync<GitCommandNotTransactionalException>();
        await ((Func<Task>)(() => tx.PushDeleteAsync("origin", "main", Token))).Should().ThrowAsync<GitCommandNotTransactionalException>();
        await ((Func<Task>)(() => tx.Worktree.RemoveAsync(Repository.Path, false, Token))).Should().ThrowAsync<GitCommandNotTransactionalException>();
        GitAssertions.HaveBranch(Repository, "gone");
    }

    [Fact]
    public async Task Not_needed_commands_run_without_journal()
    {
        var journal = new RecordingGitJournal();

        await Git.BeginTransaction(journal).In(Repository.Path).StatusAsync(new GitStatusOptions("main"), Token);

        journal.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Lock_contention_is_retried()
    {
        var lockFile = Path.Combine(Repository.Path, ".git", "index.lock");
        File.WriteAllText(lockFile, string.Empty);
        Repository.WriteFile("a.txt", "a\n");
        _ = Task.Run(async () =>
        {
            await Task.Delay(120, Token);
            File.Delete(lockFile);
        }, Token);

        await Repo.CommitAsync(new GitCommitRequest("After lock", []), Token);

        Repository.Git(null, "log", "-1", "--format=%s").Trim().Should().Be("After lock");
    }

    [Fact]
    public async Task Exhausted_retries_are_reported()
    {
        File.WriteAllText(Path.Combine(Repository.Path, ".git", "index.lock"), string.Empty);
        Repository.WriteFile("a.txt", "a\n");

        var act = () => Repo.CommitAsync(new GitCommitRequest("Locked", []), Token);

        await act.Should().ThrowAsync<GitLockTimeoutException>();
    }
}
