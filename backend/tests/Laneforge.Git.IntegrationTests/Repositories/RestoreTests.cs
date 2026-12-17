namespace Laneforge.Git.IntegrationTests.Repositories;

public sealed class RestoreTests : GitTestBase
{
    [Fact]
    public async Task Restores_tracked_and_deletes_untracked_with_one_cat_file()
    {
        Repository.WriteFile("README.md", "changed\n").WriteFile("new.txt", "x\n");
        Harness.Processes.Reset();

        await Repo.RestoreAsync(["README.md", "new.txt"], Token);

        File.ReadAllText(Path.Combine(Repository.Path, "README.md")).Should().Be("# Test\n");
        File.Exists(Path.Combine(Repository.Path, "new.txt")).Should().BeFalse();
        GitAssertions.HaveCleanIndex(Repository);
        Harness.Processes.Started.Count(command => command.StartsWith("cat-file", StringComparison.Ordinal)).Should().Be(1);
    }

    [Fact]
    public async Task Paths_outside_are_rejected()
    {
        var act = () => Repo.RestoreAsync([Path.Combine(Repository.RootPath, "x.txt")], Token);

        await act.Should().ThrowAsync<GitPathOutsideWorktreeException>();
    }
}
