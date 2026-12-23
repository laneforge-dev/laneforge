using Laneforge.BenchmarkReport.IntegrationTests.Support;

namespace Laneforge.BenchmarkReport.IntegrationTests.ScriptReport;

public sealed class ScriptReportCommandTests : IDisposable
{
    private readonly ToolHarness _tool = BenchmarkReportHarness.Create();

    [Fact]
    public async Task Both_sides_land_in_one_result_file()
    {
        var output = _tool.PathOf("results", "cli-hook-start.md");

        var before = await _tool.RunAsync("script-report", Measurement("before", 7.4), "before", output);
        var after = await _tool.RunAsync("script-report", Measurement("after", 11.7), "after", output);

        before.ExitCode.Should().Be(0, before.Error);
        after.ExitCode.Should().Be(0, after.Error);
        after.Output.Should().Be(output + "\n");
        File.ReadAllText(output).Should()
            .Contain("| Code | old | new |")
            .And.Contain("| `Hook command, median` | 7.4 ms | 11.7 ms | +58% ❌ | 100 ms | 12% | 🟢 |");
    }

    [Fact]
    public async Task An_unknown_side_fails()
    {
        var result = await _tool.RunAsync("script-report", Measurement("before", 7.4), "sideways", _tool.PathOf("result.md"));

        result.ExitCode.Should().Be(1);
        result.Error.Should().Be("'sideways' is not before or after\n");
        File.Exists(_tool.PathOf("result.md")).Should().BeFalse();
    }

    [Fact]
    public async Task A_case_without_a_target_fails()
    {
        var measurement = _tool.WriteFile("title=T\ncode=c\nentry=e\nmachine=m\ninput=i\ncase=Unknown|1|ms\n", "unknown");

        var result = await _tool.RunAsync("script-report", measurement, "before", _tool.PathOf("result.md"));

        result.ExitCode.Should().Be(1);
        result.Error.Should().Contain("no target for Unknown");
    }

    public void Dispose() => _tool.Dispose();

    private string Measurement(string side, double median) => _tool.WriteFile(
        FormattableString.Invariant($"title=Cli hook start\ncode={(side == "before" ? "old" : "new")}\nentry=script\nmachine=Apple M5\ninput=50 runs\ncase=Hook command, median|{median}|ms\n"),
        side);
}
