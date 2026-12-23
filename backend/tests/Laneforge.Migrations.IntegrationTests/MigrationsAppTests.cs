using System.Reflection;
using Laneforge.Migrations.IntegrationTests.Support;

namespace Laneforge.Migrations.IntegrationTests;

public sealed class MigrationsAppTests : IDisposable
{
    private readonly RecordingDotnetEf _ef = new();
    private readonly ToolHarness _tool;

    public MigrationsAppTests() => _tool = MigrationsHarness.Create(_ef);

    [Fact]
    public async Task Help_lists_the_commands()
    {
        var result = await _tool.RunAsync("--help");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("add").And.Contain("check").And.Contain("changed entity model");
        result.Error.Should().BeEmpty();
    }

    [Fact]
    public async Task Add_help_names_the_migration_argument()
    {
        var result = await _tool.RunAsync("add", "--help");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("Migration name");
    }

    [Fact]
    public async Task Version_prints_the_informational_version()
    {
        var version = typeof(MigrationsApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

        var result = await _tool.RunAsync("--version");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Be(version + "\n");
    }

    [Fact]
    public async Task A_missing_command_returns_usage_and_help()
    {
        var result = await _tool.RunAsync();

        result.ExitCode.Should().Be(64);
        result.Error.Should().StartWith("Required command was not provided.");
        result.Output.Should().Contain("add").And.Contain("check");
        _ef.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task An_unknown_command_returns_usage()
    {
        var result = await _tool.RunAsync("bogus");

        result.ExitCode.Should().Be(64);
        result.Error.Should().Contain("Unrecognized command or argument 'bogus'.");
    }

    [Fact]
    public async Task An_unknown_option_returns_usage()
    {
        var result = await _tool.RunAsync("add", "AddLaneColor", "--bogus");

        result.ExitCode.Should().Be(64);
        result.Error.Should().Contain("--bogus");
        _ef.Calls.Should().BeEmpty();
    }

    public void Dispose() => _tool.Dispose();
}
