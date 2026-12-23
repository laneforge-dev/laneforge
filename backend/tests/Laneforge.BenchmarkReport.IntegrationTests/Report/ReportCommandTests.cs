using Laneforge.BenchmarkReport.IntegrationTests.Support;

namespace Laneforge.BenchmarkReport.IntegrationTests.Report;

public sealed class ReportCommandTests : IDisposable
{
    private readonly ToolHarness _tool = BenchmarkReportHarness.Create();

    [Fact]
    public async Task The_result_file_compares_both_sides_and_prints_its_path()
    {
        BenchmarkReportHarness.WriteReport(_tool, "baseline", 800_000);
        BenchmarkReportHarness.WriteReport(_tool, "after", 400_000);

        var result = await _tool.RunAsync("report", "AgentsHooksBenchmarks");

        result.ExitCode.Should().Be(0, result.Error);
        result.Output.Should().Be(Path.Combine("backend", "benchmarks", "results", "agents-hooks.md") + "\n");
        File.ReadAllText(_tool.PathOf("backend", "benchmarks", "results", "agents-hooks.md")).Should()
            .Contain("| `Parse` | 800 μs | 400 μs | -50% ✅ |")
            .And.Contain("**Verdict:** TODO");
    }

    [Fact]
    public async Task A_class_without_an_after_report_fails()
    {
        var result = await _tool.RunAsync("report", "MissingBenchmarks");

        result.ExitCode.Should().Be(1);
        result.Error.Should().Be("no after report for MissingBenchmarks; run it first\n");
    }

    [Fact]
    public async Task A_case_without_a_target_fails()
    {
        _tool.WriteFile("| Scenario | Case | Target | Reason |\n|---|---|---|---|\n", "backend", "benchmarks", "targets.md");
        BenchmarkReportHarness.WriteReport(_tool, "baseline", 800_000);
        BenchmarkReportHarness.WriteReport(_tool, "after", 400_000);

        var result = await _tool.RunAsync("report", "AgentsHooksBenchmarks");

        result.ExitCode.Should().Be(1);
        result.Error.Should().Contain("no target for AgentsHooksBenchmarks.Parse");
    }

    [Fact]
    public async Task An_after_case_without_a_baseline_fails()
    {
        BenchmarkReportHarness.WriteReport(_tool, "after", 400_000);

        var result = await _tool.RunAsync("report", "AgentsHooksBenchmarks");

        result.ExitCode.Should().Be(1);
        result.Error.Should().Be("missing baseline for AgentsHooksBenchmarks.Parse\n");
    }

    public void Dispose() => _tool.Dispose();
}
