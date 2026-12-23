using Laneforge.BenchmarkReport.IntegrationTests.Support;

namespace Laneforge.BenchmarkReport.IntegrationTests;

public sealed class BenchmarkReportAppTests : IDisposable
{
    private readonly ToolHarness _tool = BenchmarkReportHarness.Create();

    [Fact]
    public async Task Help_lists_the_commands()
    {
        var result = await _tool.RunAsync("--help");

        result.ExitCode.Should().Be(0);
        result.Output.Should()
            .Contain("fixtures").And.Contain("run").And.Contain("report").And.Contain("script-report")
            .And.Contain("Generate the benchmark fixtures");
        result.Error.Should().BeEmpty();
    }

    [Fact]
    public async Task Run_help_lists_the_options_the_scripts_pass()
    {
        var result = await _tool.RunAsync("run", "--help");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("--baseline-ref").And.Contain("bench/baseline").And.Contain("--skip-idle-check");
    }

    [Fact]
    public async Task A_missing_command_returns_usage_and_help()
    {
        var result = await _tool.RunAsync();

        result.ExitCode.Should().Be(64);
        result.Error.Should().StartWith("Required command was not provided.");
        result.Output.Should().Contain("script-report");
    }

    [Fact]
    public async Task An_unknown_command_returns_usage()
    {
        var result = await _tool.RunAsync("bogus");

        result.ExitCode.Should().Be(64);
        result.Error.Should().Contain("Unrecognized command or argument 'bogus'.");
    }

    [Theory]
    [InlineData("fixtures", "--seed")]
    [InlineData("fixtures", "--seed", "many")]
    [InlineData("report", "AgentsHooksBenchmarks", "--bogus")]
    [InlineData("script-report", "measurement", "before")]
    public async Task Invalid_arguments_return_usage(params string[] arguments)
    {
        var result = await _tool.RunAsync(arguments);

        result.ExitCode.Should().Be(64);
        result.Error.Should().NotBeEmpty();
    }

    public void Dispose() => _tool.Dispose();
}
