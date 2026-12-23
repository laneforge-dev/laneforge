namespace Laneforge.Git.IntegrationTests.Repositories;

public sealed class StashTests : GitTestBase
{
    [Fact]
    public async Task Push_creates_an_entry()
    {
        Repository.WriteFile("README.md", "changed\n").WriteFile("new.txt", "n\n");

        await Repo.Stash.PushAsync("laneforge parked", Token);

        GitAssertions.HaveCleanIndex(Repository);
        (await Repo.Stash.ListAsync(includeFiles: false, Token)).Should().ContainSingle().Which.Message.Should().Be("laneforge parked");
    }

    [Fact]
    public async Task List_without_files_runs_no_stash_show()
    {
        Repository.WithStash("one");
        Harness.Processes.Reset();

        var entries = await Repo.Stash.ListAsync(includeFiles: false, Token);

        entries.Single().Files.Should().BeEmpty();
        Harness.Processes.Started.Should().NotContain(command => command.StartsWith("stash show", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Files_of_one_entry()
    {
        Repository.WithStash("one", "parked.txt");
        var entry = (await Repo.Stash.ListAsync(includeFiles: false, Token)).Single();

        (await Repo.Stash.FilesAsync(entry.Commit, Token)).Should().ContainSingle(file => file.Path == "parked.txt");
    }
}
