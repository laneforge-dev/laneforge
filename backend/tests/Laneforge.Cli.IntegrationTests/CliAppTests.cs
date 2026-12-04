using System.Reflection;

namespace Laneforge.Cli.IntegrationTests;

public sealed class CliAppTests
{
    [Fact]
    public async Task Help_Should_ListCommands()
    {
        var result = await CliTest.RunAsync(["--help"]);

        result.ExitCode.Should().Be(0);
        result.Output.Should()
            .Contain("radar").And.Contain("Analyze conflicting lanes in a repository")
            .And.Contain("agents").And.Contain("List agents known to the running Laneforge app");
        result.Error.Should().BeEmpty();
    }

    [Fact]
    public async Task RadarHelp_Should_ListOptions()
    {
        var result = await CliTest.RunAsync(["radar", "--help"]);

        result.ExitCode.Should().Be(0);
        result.Output.Should()
            .Contain("--repo").And.Contain("Repository path")
            .And.Contain("--base").And.Contain("Base branch")
            .And.Contain("--json").And.Contain("Print JSON");
    }

    [Fact]
    public async Task AgentsHelp_Should_ListOptions()
    {
        var result = await CliTest.RunAsync(["agents", "--help"]);

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("--json").And.Contain("Print JSON");
    }

    [Fact]
    public async Task Version_Should_PrintInformationalVersion()
    {
        var version = typeof(CliApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

        var result = await CliTest.RunAsync(["--version"]);

        result.ExitCode.Should().Be(0);
        result.Output.Should().Be(version + Environment.NewLine);
    }

    [Fact]
    public async Task Cli_Should_ReturnOneAndHelp_When_CommandIsMissing()
    {
        var result = await CliTest.RunAsync([]);

        result.ExitCode.Should().Be(1);
        result.Error.Should().StartWith("Required command was not provided.");
        result.Output.Should().Contain("radar").And.Contain("agents");
    }

    [Fact]
    public async Task Cli_Should_ReturnOneAndHelp_When_CommandIsUnknown()
    {
        var result = await CliTest.RunAsync(["bogus"]);

        result.ExitCode.Should().Be(1);
        result.Error.Should().Contain("Unrecognized command or argument 'bogus'.");
        result.Output.Should().Contain("radar").And.Contain("agents");
    }

    [Fact]
    public async Task Cli_Should_ReturnOne_When_OptionIsUnknown()
    {
        var result = await CliTest.RunAsync(["radar", "--bogus"]);

        result.ExitCode.Should().Be(1);
        result.Error.Should().Contain("--bogus");
    }

    [Fact]
    public async Task Cli_Should_ReturnOne_When_OptionValueIsMissing()
    {
        var result = await CliTest.RunAsync(["radar", "--repo"]);

        result.ExitCode.Should().Be(1);
        result.Error.Should().Contain("repo");
    }
}
