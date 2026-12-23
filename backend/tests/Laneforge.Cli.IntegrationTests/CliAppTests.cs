using System.Reflection;
using Laneforge.Testing.Hosting;

namespace Laneforge.Cli.IntegrationTests;

public sealed class CliAppTests : IDisposable
{
    private readonly CliHarness _cli = new();

    [Fact]
    public async Task Help_Should_ListCommands()
    {
        var result = await _cli.RunAsync("--help");

        result.ExitCode.Should().Be(0);
        result.Output.Should()
            .Contain("radar").And.Contain("Analyze conflicting lanes in a repository")
            .And.Contain("agents").And.Contain("List the agents Laneforge supports");
        result.Error.Should().BeEmpty();
    }

    [Fact]
    public async Task RadarHelp_Should_ListOptions()
    {
        var result = await _cli.RunAsync("radar", "--help");

        result.ExitCode.Should().Be(0);
        result.Output.Should()
            .Contain("--repo").And.Contain("Repository path")
            .And.Contain("--base").And.Contain("Base branch")
            .And.Contain("--json").And.Contain("Print JSON");
    }

    [Fact]
    public async Task AgentsHelp_Should_ListOptions()
    {
        var result = await _cli.RunAsync("agents", "--help");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("--json").And.Contain("Print JSON");
    }

    [Fact]
    public async Task Version_Should_PrintInformationalVersion()
    {
        var version = typeof(CliApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

        var result = await _cli.RunAsync("--version");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Be(version + Environment.NewLine);
    }

    [Fact]
    public async Task Cli_Should_ReturnUsageAndHelp_When_CommandIsMissing()
    {
        var result = await _cli.RunAsync();

        result.ExitCode.Should().Be(64);
        result.Error.Should().StartWith("Required command was not provided.");
        result.Output.Should().Contain("radar").And.Contain("agents");
    }

    [Fact]
    public async Task Cli_Should_ReturnUsageAndHelp_When_CommandIsUnknown()
    {
        var result = await _cli.RunAsync("bogus");

        result.ExitCode.Should().Be(64);
        result.Error.Should().Contain("Unrecognized command or argument 'bogus'.");
        result.Output.Should().Contain("radar").And.Contain("agents");
    }

    [Fact]
    public async Task Cli_Should_ReturnUsage_When_OptionIsUnknown()
    {
        var result = await _cli.RunAsync("radar", "--bogus");

        result.ExitCode.Should().Be(64);
        result.Error.Should().Contain("--bogus");
    }

    [Fact]
    public async Task Cli_Should_ReturnUsage_When_OptionValueIsMissing()
    {
        var result = await _cli.RunAsync("radar", "--repo");

        result.ExitCode.Should().Be(64);
        result.Error.Should().Contain("repo");
    }

    [Theory]
    [InlineData("claude")]
    [InlineData("usage")]
    [InlineData("codex")]
    public async Task Removed_commands_are_unknown(string command)
    {
        var result = await _cli.RunAsync(command);

        result.ExitCode.Should().Be(64);
        result.Error.Should().Contain($"'{command}'");
    }

    [Fact]
    public void Exit_codes_follow_the_error_kind()
    {
        Laneforge.CommandLine.Errors.CommandExitCodes.Of(LaneforgeErrorKind.Invalid).Should().Be(2);
        Laneforge.CommandLine.Errors.CommandExitCodes.Of(LaneforgeErrorKind.Unavailable).Should().Be(3);
        Laneforge.CommandLine.Errors.CommandExitCodes.Of(LaneforgeErrorKind.NotFound).Should().Be(1);
    }

    public void Dispose() => _cli.Dispose();
}
