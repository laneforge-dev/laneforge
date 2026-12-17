using Laneforge.Git.Abstraction.Transactions;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Changes;
using Laneforge.Git.Models.Commands;
using Laneforge.Git.Models.Transactions;
using Laneforge.Testing.Git;
using Laneforge.Git.Models.Repositories;

namespace Laneforge.App.UnitTests.Fakes;

public sealed class FakeGitTests
{
    private const string Repository = "/repo";

    [Fact]
    public async Task Transaction_records_undo_before_a_supported_command()
    {
        var git = new FakeGit().WithRepository(Repository);
        var headBefore = git.State.Branches[Repository]["main"];
        var journal = new HeadCapturingJournal(git, Repository);

        var committed = await git.BeginTransaction(journal).In(Repository).CommitAsync(new GitCommitRequest("Change", []), CancellationToken.None);

        journal.Entries.Should().Equal(new GitJournalEntry(GitCommand.Commit, GitJournalPhase.Undo, Repository));
        journal.HeadsAtRecord.Should().Equal(headBefore);
        git.State.Branches[Repository]["main"].Should().Be(committed.Sha);
    }

    [Fact]
    public async Task Transaction_records_finalize_after_a_finalize_command()
    {
        var git = new FakeGit().WithRepository(Repository);
        var journal = new FakeGitJournal();

        await git.BeginTransaction(journal).In(Repository).Worktree.AddAsync(new GitWorktreeAdd("/lane", "lane", "main"), CancellationToken.None);

        journal.Entries.Select(entry => entry.Phase).Should().Equal(GitJournalPhase.Undo, GitJournalPhase.Finalize);
    }

    [Fact]
    public async Task Transaction_rejects_a_not_possible_command()
    {
        var git = new FakeGit().WithRepository(Repository);
        var journal = new FakeGitJournal();

        var push = () => git.BeginTransaction(journal).In(Repository).PushAsync(new GitPushRequest("origin", ["main"]), CancellationToken.None);

        (await push.Should().ThrowAsync<GitCommandNotTransactionalException>()).Which.Command.Should().Be(GitCommand.Push);
        journal.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Commands_outside_a_transaction_run_without_journal()
    {
        var git = new FakeGit().WithRepository(Repository);

        await git.In(Repository).PushAsync(new GitPushRequest("origin", ["main"]), CancellationToken.None);

        git.State.Calls.Should().ContainSingle().Which.Command.Should().Be(GitCommand.Push);
    }
}
