namespace Laneforge.Git.IntegrationTests.Transactions;

public sealed class LocalMergeUndoTests : TransactionTestBase
{
    [Fact]
    public async Task Merge_undo_resets_to_pre_merge_commit()
    {
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("f.txt", "f\n", lane).CommitAll("Feature", lane);
        Repository.WriteFile("m.txt", "m\n").CommitAll("Main");
        var head = Repository.Head();
        var journal = new RecordingGitJournal();

        await Git.BeginTransaction(journal).In(Repository.Path).MergeAsync(new GitMergeRequest("feature", GitMergeMode.NoFastForward), Token);
        await UndoAllAsync(Git, journal);

        Repository.Head().Should().Be(head);
        GitAssertions.HaveCleanIndex(Repository);
    }

    [Fact]
    public async Task Fast_forward_undo()
    {
        var head = Repository.Head();
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("f.txt", "f\n", lane).CommitAll("Feature", lane);
        var journal = new RecordingGitJournal();

        await Git.BeginTransaction(journal).In(Repository.Path).MergeAsync(new GitMergeRequest("feature", GitMergeMode.Default), Token);
        Repository.Head().Should().NotBe(head);
        await UndoAllAsync(Git, journal);

        Repository.Head().Should().Be(head);
    }

    [Fact]
    public async Task Merge_undo_blocked_when_head_moved()
    {
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("f.txt", "f\n", lane).CommitAll("Feature", lane);
        var journal = new RecordingGitJournal();
        await Git.BeginTransaction(journal).In(Repository.Path).MergeAsync(new GitMergeRequest("feature", GitMergeMode.NoFastForward), Token);
        Repository.WriteFile("x.txt", "x\n").CommitAll("On top");

        var act = () => Git.UndoAsync(journal.UndoEntries.Single(), Token);

        await act.Should().ThrowAsync<GitUndoBlockedException>();
    }
}
