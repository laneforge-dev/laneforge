namespace Laneforge.Git.IntegrationTests.Repositories;

public sealed class AbortTests : GitTestBase
{
    [Fact]
    public async Task Foreign_merge_is_aborted()
    {
        Repository.WithMergeInProgress();

        await Repo.AbortAsync(Token);

        File.Exists(Path.Combine(Repository.Path, ".git", "MERGE_HEAD")).Should().BeFalse();
        GitAssertions.HaveCleanIndex(Repository);
    }

    [Fact]
    public async Task Foreign_rebase_is_aborted()
    {
        Repository.WithConflictOn("other", "README.md");
        Repository.TryGit(null, "rebase", "other");

        await Repo.AbortAsync(Token);

        Directory.Exists(Path.Combine(Repository.Path, ".git", "rebase-merge")).Should().BeFalse();
        Repository.Git(null, "branch", "--show-current").Trim().Should().Be("main");
    }

    [Fact]
    public async Task Nothing_in_progress_is_a_no_op()
    {
        var head = Repository.Head();

        await Repo.AbortAsync(Token);

        Repository.Head().Should().Be(head);
    }
}
