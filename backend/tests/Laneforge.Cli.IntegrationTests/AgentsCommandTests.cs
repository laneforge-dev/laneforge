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
}
