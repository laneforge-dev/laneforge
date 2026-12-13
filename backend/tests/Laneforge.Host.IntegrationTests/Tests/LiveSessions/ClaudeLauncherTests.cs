using System.Text.Json;
using System.Text.RegularExpressions;

namespace Laneforge.Host.IntegrationTests.Tests.LiveSessions;

public sealed class ClaudeLauncherTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly string _pluginDirectory;
    private readonly string _workDirectory;

    public ClaudeLauncherTests()
    {
        _pluginDirectory = Path.Combine(_directory, "plugin");
        _workDirectory = Path.Combine(_directory, "work");
        Directory.CreateDirectory(Path.Combine(_pluginDirectory, ".claude-plugin"));
        File.WriteAllText(Path.Combine(_pluginDirectory, ".claude-plugin", "plugin.json"), """{"name":"laneforge"}""");
        Directory.CreateDirectory(_workDirectory);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Claude_Should_StartClaudeWithPluginAndForwardArgumentsAndExitCode()
    {
        await using var cli = InteractiveCliProcess.Start(
            ["claude", "--model", "a b", "--json"],
            Environment(Path.Combine(_directory, "hook.json")),
            _workDirectory);

        var output = await cli.WaitForOutputAsync(text => text.Contains("fake claude terminal"), Token);
        await cli.WriteLineAsync("exit 7");

        output.Should().Contain($"""["--plugin-dir","{Escape(_pluginDirectory)}","--model","a b","--json"]""");
        (await cli.WaitForExitAsync(Token)).Should().Be(7);
    }

    [Fact]
    public async Task Claude_Should_HandIdleSessionToLaneforgeAndResumeItOnEnter()
    {
        await HandOffAndResumeAsync(Environment);
    }

    [Fact]
    public async Task Claude_Should_StopSessionWithCtrlC_When_HandedOffOnWindows()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "The Ctrl+C stop runs only on Windows.");

        var output = await HandOffAndResumeAsync(Environment);

        output.Should().Contain("fake claude interrupted");
    }

    [Fact]
    public async Task Claude_Should_KillSessionAndRestoreConsoleMode_When_ClaudeIgnoresCtrlC()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "The Ctrl+C stop runs only on Windows.");

        var output = await HandOffAndResumeAsync(discoveryFile =>
        {
            var environment = Environment(discoveryFile);
            environment["FAKE_CLAUDE_IGNORE_INTERRUPT"] = "1";
            return environment;
        });

        output.Should().Contain("fake claude ignored interrupt");
        var modes = Regex.Matches(output, "fake claude console mode (-?\\d+)").Select(match => match.Groups[1].Value).ToArray();
        modes.Should().HaveCount(2);
        modes[0].Should().NotBe("0").And.NotBe("-1");
        modes[1].Should().Be(modes[0]);
    }

    private async Task<string> HandOffAndResumeAsync(Func<string, Dictionary<string, string>> environment)
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HookApi.ReadDiscoveryAsync(server, Token);
        var workDirectory = await server.ObservedWorkspaceAsync(Token);
        var externalId = Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, workDirectory, externalId),
            ObservedLogs.ClaudeUser(externalId, workDirectory, "Look around"),
            Token);
        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == externalId, Token);
        await using var cli = InteractiveCliProcess.Start(
            ["claude", "--session-id", externalId],
            environment(server.DiscoveryFilePath),
            workDirectory);
        await cli.WaitForOutputAsync(text => text.Contains($"fake claude terminal {externalId}"), Token);

        await Eventually.WaitForAsync(
            async () =>
            {
                using var response = await AgentApi.PostContinueAsync(server.Client, session.Id, false, Token);
                return response.StatusCode;
            },
            status => status == HttpStatusCode.OK,
            status => $"Laneforge did not accept the handoff request ({status}).",
            TimeSpan.FromSeconds(15),
            TimeSpan.FromMilliseconds(200),
            Token);
        await cli.WaitForOutputAsync(text => text.Contains("Claude session moved to Laneforge. Press Enter to bring it back here."), Token);
        (await AgentApi.GetSessionAsync(server.Client, session.Id, Token)).Kind.Should().Be(AgentSessionKindContract.Managed);

        await cli.WriteLineAsync("");
        await cli.WaitForOutputAsync(text => text.Contains($"""
            "--resume","{externalId}"]
            """), Token);
        (await AgentApi.GetSessionAsync(server.Client, session.Id, Token)).Kind.Should().Be(AgentSessionKindContract.Observed);
        await cli.WriteLineAsync("exit 7");

        (await cli.WaitForExitAsync(Token)).Should().Be(7);
        return cli.Output;
    }

    [Fact]
    public async Task Claude_Should_Fail_When_ClaudeIsMissing()
    {
        var environment = Environment(Path.Combine(_directory, "hook.json"));
        environment["LANEFORGE_CLAUDE_PATH"] = Path.Combine(_directory, "missing-claude");

        await using var cli = InteractiveCliProcess.Start(["claude"], environment, _workDirectory);

        (await cli.WaitForExitAsync(Token)).Should().Be(1);
        cli.Output.Should().Contain("Claude Code was not found");
    }

    [Fact]
    public async Task Claude_Should_Fail_When_PluginIsMissing()
    {
        var environment = Environment(Path.Combine(_directory, "hook.json"));
        environment["LANEFORGE_CLAUDE_PLUGIN_DIR"] = Path.Combine(_directory, "missing-plugin");

        await using var cli = InteractiveCliProcess.Start(["claude"], environment, _workDirectory);

        (await cli.WaitForExitAsync(Token)).Should().Be(1);
        cli.Output.Should().Contain("The Laneforge Claude plugin is missing");
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private Dictionary<string, string> Environment(string discoveryFile) => new()
    {
        ["LANEFORGE_HOOK_FILE"] = discoveryFile,
        ["LANEFORGE_CLAUDE_PATH"] = FakeAgentExecutables.Claude,
        ["LANEFORGE_CLAUDE_PLUGIN_DIR"] = _pluginDirectory
    };

    private static string Escape(string value) => JsonEncodedText.Encode(value).Value;
}
