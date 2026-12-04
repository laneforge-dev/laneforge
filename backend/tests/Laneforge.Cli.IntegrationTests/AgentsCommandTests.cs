namespace Laneforge.Cli.IntegrationTests;

public sealed class AgentsCommandTests
{
    [Fact]
    public async Task Agents_Should_ReturnOne_When_DiscoveryFileIsMissing()
    {
        var environment = new Dictionary<string, string?>
        {
            ["LANEFORGE_HOOK_FILE"] = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "hook.json")
        };

        var result = await CliTest.RunAsync(["agents"], environment);

        result.ExitCode.Should().Be(1);
        result.Error.Should().Be("Laneforge is not running." + Environment.NewLine);
    }

    [Fact]
    public async Task Agents_Should_ReturnOne_When_DiscoveryFileIsBroken()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        await File.WriteAllTextAsync(path, "not json", TestContext.Current.CancellationToken);
        try
        {
            var result = await CliTest.RunAsync(["agents", "--json"], new Dictionary<string, string?> { ["LANEFORGE_HOOK_FILE"] = path });

            result.ExitCode.Should().Be(1);
            result.Output.Should().BeEmpty();
            result.Error.Should().Be("Laneforge is not running." + Environment.NewLine);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
