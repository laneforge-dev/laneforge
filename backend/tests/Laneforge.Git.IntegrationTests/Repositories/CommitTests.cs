namespace Laneforge.Git.IntegrationTests.Repositories;

public sealed class CommitTests : GitTestBase
{
    [Fact]
    public async Task Commits_only_selected_files()
    {
        Repository.WriteFile("a.txt", "a\n").WriteFile("b.txt", "b\n");

        var committed = await Repo.CommitAsync(new GitCommitRequest("Only a", ["a.txt"]), Token);

        committed.Sha.Should().Be(Repository.Head());
        Repository.Git(null, "status", "--porcelain").Trim().Should().Be("?? b.txt");
    }

    [Fact]
    public async Task Commits_all_changes_with_message_from_stdin()
    {
        Repository.WriteFile("a.txt", "a\n").DeleteFile("README.md");

        await Repo.CommitAsync(new GitCommitRequest("Subject\n\nBody line", []), Token);

        Repository.Git(null, "log", "-1", "--format=%B").Trim().Should().Be("Subject\n\nBody line");
        GitAssertions.HaveCleanIndex(Repository);
    }

    [Fact]
    public async Task Paths_outside_the_worktree_are_rejected()
    {
        var act = () => Repo.CommitAsync(new GitCommitRequest("Escape", ["../outside.txt"]), Token);

        await act.Should().ThrowAsync<GitPathOutsideWorktreeException>();
    }

    [Fact]
    public async Task Hook_rejection_restores_the_index()
    {
        Repository.WriteHook("pre-commit", "#!/bin/sh\necho 'blocked by hook' >&2\nexit 1\n");
        Repository.WriteFile("a.txt", "a\n");
        var head = Repository.Head();

        var act = () => Repo.CommitAsync(new GitCommitRequest("Blocked", []), Token);

        await act.Should().ThrowAsync<GitHookRejectedException>();
        Repository.Head().Should().Be(head);
        Repository.Git(null, "diff", "--cached", "--name-only").Trim().Should().BeEmpty();
    }

    [Fact]
    public async Task Merge_in_progress_blocks_commit()
    {
        Repository.WithMergeInProgress();

        var act = () => Repo.CommitAsync(new GitCommitRequest("No", []), Token);

        await act.Should().ThrowAsync<GitOperationInProgressException>();
    }
}
