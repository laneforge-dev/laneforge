namespace Laneforge.Git.IntegrationTests.Repositories;

public sealed class PullTests : GitTestBase
{
    private string PrepareRemoteChange(string file, string content)
    {
        Repository.AddOrigin();
        var clone = Repository.Clone("other");
        Repository.WriteFile(file, content, clone).CommitAll("Remote change", clone);
        Repository.Git(clone, "push", "--quiet", "origin", "HEAD:main");
        return clone;
    }

    [Fact]
    public async Task Merges_when_unset()
    {
        PrepareRemoteChange("remote.txt", "r\n");
        Repository.WriteFile("local.txt", "l\n").CommitAll("Local");

        var result = await Repo.PullAsync(Token);

        result.Outcome.Should().Be(GitMergeOutcome.Merged);
        Repository.Git(null, "rev-list", "--parents", "-1", "HEAD").Trim().Split(' ').Should().HaveCount(3);
    }

    [Fact]
    public async Task Rebases_when_configured()
    {
        PrepareRemoteChange("remote.txt", "r\n");
        Repository.WithRebaseConfig();
        Repository.WriteFile("local.txt", "l\n").CommitAll("Local");

        var result = await Repo.PullAsync(Token);

        result.Outcome.Should().Be(GitMergeOutcome.Merged);
        Repository.Git(null, "rev-list", "--parents", "-1", "HEAD").Trim().Split(' ').Should().HaveCount(2);
        Repository.Git(null, "log", "-1", "--format=%s").Trim().Should().Be("Local");
    }

    [Fact]
    public async Task Preflight_conflict_changes_nothing()
    {
        PrepareRemoteChange("README.md", "remote\n");
        Repository.WriteFile("README.md", "local\n").CommitAll("Local");
        var head = Repository.Head();

        var result = await Repo.PullAsync(Token);

        result.Outcome.Should().Be(GitMergeOutcome.Conflicts);
        result.ConflictedFiles.Should().Equal("README.md");
        Repository.Head().Should().Be(head);
        File.ReadAllText(Path.Combine(Repository.Path, "README.md")).Should().Be("local\n");
        GitAssertions.HaveCleanIndex(Repository);
    }

    [Fact]
    public async Task Local_changes_in_the_way_are_reported()
    {
        PrepareRemoteChange("README.md", "remote\n");
        Repository.WriteFile("README.md", "dirty\n");

        var act = () => Repo.PullAsync(Token);

        await act.Should().ThrowAsync<GitLocalChangesException>();
        File.ReadAllText(Path.Combine(Repository.Path, "README.md")).Should().Be("dirty\n");
    }

    [Fact]
    public async Task Missing_upstream_is_reported()
    {
        var act = () => Repo.PullAsync(Token);

        await act.Should().ThrowAsync<GitUpstreamMissingException>();
    }

    [Fact]
    public async Task Up_to_date()
    {
        Repository.AddOrigin();

        (await Repo.PullAsync(Token)).Outcome.Should().Be(GitMergeOutcome.UpToDate);
    }
}
