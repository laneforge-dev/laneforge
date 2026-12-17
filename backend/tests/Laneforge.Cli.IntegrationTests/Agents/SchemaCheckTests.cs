using Laneforge.Testing.Hosting;
using Laneforge.Testing.Store;

namespace Laneforge.Cli.IntegrationTests.Agents;

public sealed class SchemaCheckTests : IDisposable
{
    private readonly CliHarness _cli = new();

    private string DatabasePath => Path.Combine(_cli.DataRoot, "laneforge.db");

    [Fact]
    public async Task Missing_database_asks_to_start_the_app_and_creates_nothing()
    {
        var result = await _cli.RunAsync("agents", "sessions");

        result.ExitCode.Should().Be(3);
        result.Error.Should().Contain("Start the Laneforge app");
        File.Exists(DatabasePath).Should().BeFalse();
    }

    [Fact]
    public async Task Outdated_database_asks_to_start_the_app()
    {
        await File.WriteAllBytesAsync(DatabasePath, [], TestContext.Current.CancellationToken);

        var result = await _cli.RunAsync("agents", "sessions");

        result.ExitCode.Should().Be(3);
        result.Error.Should().Contain("Start the Laneforge app");
    }

    [Fact]
    public async Task Current_database_lists_sessions()
    {
        await using var store = await TestStore.CreateAsync(TestContext.Current.CancellationToken);
        File.Copy(store.DatabasePath, DatabasePath);

        var result = await _cli.RunAsync("agents", "sessions");

        result.ExitCode.Should().Be(0, result.Error);
        result.Output.Trim().Should().Be("ID\tAGENT\tKIND\tSTATUS\tTITLE\tCWD\tCOST");
    }

    public void Dispose() => _cli.Dispose();
}
