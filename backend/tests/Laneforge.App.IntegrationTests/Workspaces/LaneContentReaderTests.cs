using Laneforge.App.Workspaces.Lanes.Files;
using Laneforge.Testing.Files;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class LaneContentReaderTests : IAsyncLifetime
{
    private readonly string _root = Directory.CreateTempSubdirectory("laneforge-content-").FullName;
    private readonly AppHarness _harness = AppHarness.Create().Build();

    private LaneContentReader Reader => _harness.Services.GetRequiredService<LaneContentReader>();
    private string Worktree => Path.Combine(_root, "worktree");

    public ValueTask InitializeAsync()
    {
        Directory.CreateDirectory(Worktree);
        return _harness.InitializeAsync();
    }

    [Fact]
    public async Task Edited_and_deleted_files_are_never_served_from_the_cache()
    {
        var file = Path.Combine(Worktree, "a.txt");
        await File.WriteAllTextAsync(file, "one", TestContext.Current.CancellationToken);
        var first = await ReadAsync("a.txt");
        var cached = await ReadAsync("a.txt");

        await File.WriteAllTextAsync(file, "second", TestContext.Current.CancellationToken);
        var edited = await ReadAsync("a.txt");
        File.Delete(file);
        var deleted = await ReadAsync("a.txt");

        first!.Text.Should().Be("one");
        cached.Should().BeSameAs(first);
        edited!.Text.Should().Be("second");
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task Paths_outside_the_worktree_are_refused()
    {
        await File.WriteAllTextAsync(Path.Combine(_root, "secret.txt"), "secret", TestContext.Current.CancellationToken);
        Directory.CreateDirectory(Path.Combine(_root, "worktree-other"));
        await File.WriteAllTextAsync(Path.Combine(_root, "worktree-other", "secret.txt"), "secret", TestContext.Current.CancellationToken);

        (await ReadAsync("../secret.txt")).Should().BeNull();
        (await ReadAsync("../worktree-other/secret.txt")).Should().BeNull();
        (await ReadAsync(Path.Combine(_root, "secret.txt"))).Should().BeNull();
    }

    [Fact]
    public async Task Symbolic_links_are_refused()
    {
        var outside = Directory.CreateDirectory(Path.Combine(_root, "outside")).FullName;
        await File.WriteAllTextAsync(Path.Combine(outside, "secret.txt"), "secret", TestContext.Current.CancellationToken);
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(Worktree, "folder"), outside);
            File.CreateSymbolicLink(Path.Combine(Worktree, "file.txt"), Path.Combine(outside, "secret.txt"));
        }
        catch (IOException) when (OperatingSystem.IsWindows())
        {
            Assert.Skip("Creating symbolic links needs developer mode on Windows.");
        }

        (await ReadAsync("folder/secret.txt")).Should().BeNull();
        (await ReadAsync("file.txt")).Should().BeNull();
    }

    public async ValueTask DisposeAsync()
    {
        await _harness.DisposeAsync();
        TestDirectory.Delete(_root);
    }

    private Task<LaneFileContent?> ReadAsync(string path) => Reader.ReadWorktreeAsync(Worktree, path, TestContext.Current.CancellationToken);
}
