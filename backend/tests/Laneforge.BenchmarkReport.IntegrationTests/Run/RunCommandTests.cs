using Laneforge.BenchmarkReport.IntegrationTests.Support;

namespace Laneforge.BenchmarkReport.IntegrationTests.Run;

public sealed class RunCommandTests : IDisposable
{
    private readonly RecordingCommandRunner _runner = new();
    private readonly ToolHarness _tool;

    public RunCommandTests()
    {
        _tool = BenchmarkReportHarness.Create(_runner);
        Directory.CreateDirectory(_tool.PathOf("backend", "benchmarks", "fixtures"));
        _runner.OnBenchmark = arguments =>
        {
            var artifacts = arguments[^1];
            var median = artifacts.EndsWith("baseline", StringComparison.Ordinal) ? 800_000 : 400_000;
            File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(artifacts, "results")).FullName, "Laneforge.AgentsHooksBenchmarks-report-full.json"), BenchmarkReportHarness.Report(median));
        };
    }

    [Fact]
    public async Task Both_sides_run_one_after_the_other_and_the_result_file_is_written()
    {
        _tool.WriteFile("stale\t1\n", "backend", "benchmarks", "artifacts", "after", "counters.tsv");

        var result = await _tool.RunAsync("run", "AgentsHooksBenchmarks", "--skip-idle-check", "--baseline-ref", "pre-69");

        result.ExitCode.Should().Be(0, result.Error);
        result.Output.Should().Be(Path.Combine("backend", "benchmarks", "results", "agents-hooks.md") + "\n");
        _runner.Calls.Should().HaveCount(4);
        _runner.Calls[0].Should().StartWith("git worktree add --detach ").And.EndWith(" pre-69");
        _runner.Calls[1].Should().StartWith("dotnet run -c Release --project ").And.Contain("Laneforge.Benchmarks.Baseline.csproj -- --filter *.AgentsHooksBenchmarks.* --job medium --artifacts ");
        _runner.Calls[2].Should().StartWith("git worktree remove --force ");
        _runner.Calls[3].Should().Be($"dotnet run -c Release --project {Path.Combine(_tool.Root, "backend/tests/Laneforge.Benchmarks/Laneforge.Benchmarks.csproj")} -- --filter *.AgentsHooksBenchmarks.* --job medium --artifacts {_tool.PathOf("backend", "benchmarks", "artifacts", "after")}");
        _runner.Environments[_runner.Calls[3]].Should().Contain("LANEFORGE_BENCH_FIXTURES", _tool.PathOf("backend", "benchmarks", "fixtures"));
        File.Exists(_tool.PathOf("backend", "benchmarks", "artifacts", "after", "counters.tsv")).Should().BeFalse();
        File.ReadAllText(_tool.PathOf("backend", "benchmarks", "artifacts", "run.txt")).Should().Be("69\tFalse\n");
        File.ReadAllText(_tool.PathOf("backend", "benchmarks", "results", "agents-hooks.md")).Should()
            .Contain("| `Parse` | 800 μs | 400 μs | -50% ✅ |")
            .And.Contain("CPU idle check skipped");
    }

    [Fact]
    public async Task The_default_baseline_is_the_bench_baseline_branch()
    {
        var result = await _tool.RunAsync("run", "AgentsHooksBenchmarks", "--skip-idle-check");

        result.ExitCode.Should().Be(0, result.Error);
        _runner.Calls[0].Should().EndWith(" bench/baseline");
    }

    [Fact]
    public async Task An_idle_machine_passes_the_idle_check()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS() || OperatingSystem.IsWindows(), "The idle check supports macOS and Windows.");

        var result = await _tool.RunAsync("run", "AgentsHooksBenchmarks");

        result.ExitCode.Should().Be(0, result.Error);
        File.ReadAllText(_tool.PathOf("backend", "benchmarks", "artifacts", "run.txt")).Should().Be("69\tTrue\n");
    }

    [Fact]
    public async Task A_busy_machine_stops_before_the_baseline_side()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS() || OperatingSystem.IsWindows(), "The idle check supports macOS and Windows.");
        _runner.IdlePercent = 50;

        var result = await _tool.RunAsync("run", "AgentsHooksBenchmarks");

        result.ExitCode.Should().Be(3);
        result.Error.Should().Be("CPU load 50 % before the baseline side is above 20 %; stopped.\n");
        _runner.Calls.Should().NotContain(call => call.StartsWith("git", StringComparison.Ordinal) || call.StartsWith("dotnet", StringComparison.Ordinal));
    }

    public void Dispose() => _tool.Dispose();
}
