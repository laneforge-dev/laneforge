using Laneforge.Testing.Hosting;

namespace Laneforge.Cli.IntegrationTests.Radar;

public sealed class RadarCommandTests : IDisposable
{
    private readonly CliHarness _cli = new();

    [Fact]
    public async Task Radar_Should_ReturnTwoAndJson_When_LanesOverlap()
    {
        using var repository = GitTestRepository.Create();
        repository.CreateBranch("one");
        repository.CreateBranch("two");
        repository.Checkout("one");
        repository.WriteFile("src/App.cs", "class App { int One; }\n");
        repository.CommitAll("One");
        repository.Checkout("two");
        repository.WriteFile("src/App.cs", "class App { int Two; }\n");
        repository.CommitAll("Two");
        repository.Checkout("main");

        var result = await _cli.RunAsync("radar", "--repo", repository.Path, "--json");
        using var json = JsonDocument.Parse(result.Output);

        result.ExitCode.Should().Be(2);
        json.RootElement.GetProperty("baseBranch").GetString().Should().Be("main");
        json.RootElement.GetProperty("overlaps").GetArrayLength().Should().Be(1);
        json.RootElement.GetProperty("overlaps")[0].GetProperty("path").GetString().Should().Be("src/App.cs");
    }

    [Fact]
    public async Task Radar_Should_AnalyzeMainRepository_When_RunFromWorktree()
    {
        using var repository = GitTestRepository.Create();
        var worktree = repository.AddWorktree("feature", "feature");
        repository.WriteFile("feature.txt", "changed\n", worktree);

        var result = await _cli.RunAsync("radar", "--repo", worktree);

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("feature").And.Contain("yes");
    }

    [Fact]
    public async Task Radar_Should_ReturnInvalid_When_PathIsNotRepository()
    {
        var path = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        try
        {
            var result = await _cli.RunAsync("radar", "--repo", path);

            result.ExitCode.Should().Be(2);
            result.Error.Should().Be($"Folder '{path}' is not a Git repository.{Environment.NewLine}");
        }
        finally
        {
            Directory.Delete(path, true);
        }
    }

    [Fact]
    public async Task Radar_Should_ReturnInvalid_When_FolderIsMissing()
    {
        var path = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

        var result = await _cli.RunAsync("radar", "--repo", path);

        result.ExitCode.Should().Be(2);
        result.Error.Should().Be($"Folder '{path}' does not exist.{Environment.NewLine}");
    }

    [Fact]
    public async Task Radar_Should_ReturnInvalid_When_BaseBranchIsMissing()
    {
        using var repository = GitTestRepository.Create();

        var result = await _cli.RunAsync("radar", "--repo", repository.Path, "--base", "nope");

        result.ExitCode.Should().Be(2);
        result.Error.Should().Be($"Base branch 'nope' does not exist.{Environment.NewLine}");
    }

    [Fact]
    public async Task Radar_Should_ReturnInvalid_When_NoBranchHasCommits()
    {
        using var repository = GitTestRepository.Create("trunk");
        repository.Git(null, "checkout", "--quiet", "--orphan", "empty");

        var result = await _cli.RunAsync("radar", "--repo", repository.Path, "--json");

        result.ExitCode.Should().Be(2);
        result.Output.Should().BeEmpty();
        result.Error.Should().Be($"No base branch could be found.{Environment.NewLine}");
    }

    [Fact]
    public async Task Radar_Should_UseExplicitBaseBranch()
    {
        using var repository = GitTestRepository.Create("trunk");

        var result = await _cli.RunAsync("radar", "--repo", repository.Path, "--base", "trunk", "--json");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("\"baseBranch\":\"trunk\"");
    }

    public void Dispose() => _cli.Dispose();
}
