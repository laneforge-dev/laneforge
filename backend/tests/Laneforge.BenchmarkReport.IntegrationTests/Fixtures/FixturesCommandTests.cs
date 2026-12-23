using Laneforge.BenchmarkReport.IntegrationTests.Support;

namespace Laneforge.BenchmarkReport.IntegrationTests.Fixtures;

public sealed class FixturesCommandTests : IDisposable
{
    private readonly ToolHarness _tool = BenchmarkReportHarness.Create();

    [Fact]
    public async Task Fixtures_are_written_with_the_seed_and_listed_relative_to_the_root()
    {
        var result = await _tool.RunAsync("fixtures", "--seed", "7");

        result.ExitCode.Should().Be(0, result.Error);
        var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lines.Should().Contain(Path.Combine("backend", "benchmarks", "fixtures", "agents", "claude-10k.jsonl"));
        lines.Should().OnlyContain(line => File.Exists(_tool.PathOf(line)) || Directory.Exists(_tool.PathOf(line)));
        File.ReadAllText(_tool.PathOf("backend", "benchmarks", "artifacts", "run.txt")).Should().Be("7\tFalse\n");
    }

    public void Dispose() => _tool.Dispose();
}
