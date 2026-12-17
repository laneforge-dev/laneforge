namespace Laneforge.Git.IntegrationTests.Repositories;

public sealed class MergeTreeConflictTests : GitTestBase
{
    private async Task<GitMergeResult> MergeFromAsync(Action<string> theirs, Action ours)
    {
        var lane = Repository.AddWorktree("theirs", "theirs");
        theirs(lane);
        Repository.CommitAll("Theirs", lane);
        ours();
        Repository.CommitAll("Ours");
        return await Repo.MergeAsync(new GitMergeRequest("theirs", GitMergeMode.Default), Token);
    }

    [Fact]
    public async Task Content_conflict()
    {
        var head = Repository.Head();
        var result = await MergeFromAsync(lane => Repository.WriteFile("README.md", "theirs\n", lane), () => Repository.WriteFile("README.md", "ours\n"));

        result.Outcome.Should().Be(GitMergeOutcome.Conflicts);
        result.ConflictedFiles.Should().Equal("README.md");
        Repository.Git(null, "rev-parse", "HEAD~0").Trim().Should().NotBe(head);
        GitAssertions.HaveCleanIndex(Repository);
    }

    [Fact]
    public async Task Modify_delete_conflict()
    {
        var result = await MergeFromAsync(lane => Repository.DeleteFile("README.md", lane), () => Repository.WriteFile("README.md", "ours\n"));

        result.ConflictedFiles.Should().Equal("README.md");
    }

    [Fact]
    public async Task Add_add_conflict()
    {
        var result = await MergeFromAsync(lane => Repository.WriteFile("same.txt", "a\n", lane), () => Repository.WriteFile("same.txt", "b\n"));

        result.ConflictedFiles.Should().Equal("same.txt");
    }

    [Fact]
    public async Task Binary_conflict()
    {
        var result = await MergeFromAsync(
            lane => File.WriteAllBytes(Path.Combine(lane, "data.bin"), [0, 1, 2]),
            () => File.WriteAllBytes(Path.Combine(Repository.Path, "data.bin"), [0, 3, 4]));

        result.ConflictedFiles.Should().Equal("data.bin");
    }

    [Fact]
    public async Task File_directory_conflict()
    {
        var result = await MergeFromAsync(lane => Repository.WriteFile("thing", "file\n", lane), () => Repository.WriteFile("thing/inner.txt", "dir\n"));

        result.Outcome.Should().Be(GitMergeOutcome.Conflicts);
    }

    [Fact]
    public async Task Clean_non_overlapping_merge()
    {
        var result = await MergeFromAsync(lane => Repository.WriteFile("theirs.txt", "t\n", lane), () => Repository.WriteFile("ours.txt", "o\n"));

        result.Outcome.Should().Be(GitMergeOutcome.Merged);
        File.Exists(Path.Combine(Repository.Path, "theirs.txt")).Should().BeTrue();
    }

    [Fact]
    public async Task Unrelated_histories_fail()
    {
        Repository.Git(null, "checkout", "--quiet", "--orphan", "orphan");
        Repository.Git(null, "rm", "-rf", "--quiet", ".");
        Repository.WriteFile("other.txt", "o\n").CommitAll("Orphan");
        Repository.Checkout("main");

        var act = () => Repo.MergeAsync(new GitMergeRequest("orphan", GitMergeMode.Default), Token);

        await act.Should().ThrowAsync<Exception>();
    }
}
