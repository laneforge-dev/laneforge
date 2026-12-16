using System.Text.RegularExpressions;
using Laneforge.Cli.IntegrationTests.Support;

namespace Laneforge.Cli.IntegrationTests.Launch;

public sealed class ClaudeTerminalTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly string _plugin;
    private readonly string _work;
    private readonly string _discovery;

    public ClaudeTerminalTests()
    {
        _plugin = Path.Combine(_root, "data", "plugins", "claude-code", "laneforge");
        _work = Path.Combine(_root, "work");
        _discovery = Path.Combine(_root, "hook.json");
        Directory.CreateDirectory(Path.Combine(_plugin, ".claude-plugin"));
        Directory.CreateDirectory(_work);
        File.WriteAllText(Path.Combine(_plugin, ".claude-plugin", "plugin.json"), """{"name":"laneforge"}""");
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Claude_starts_with_the_plugin_and_its_arguments_and_exit_code_pass_through()
    {
        await using var cli = Start(["launch", "claude-code", "--model", "a b", "--json"]);

        var output = await cli.WaitForOutputAsync(text => text.Contains("fake claude terminal"), Token);
        await cli.WriteLineAsync("exit 7");

        output.Should().Contain($"""["--plugin-dir","{JsonEncodedText.Encode(_plugin)}","--model","a b","--json"]""");
        (await cli.WaitForExitAsync(Token)).Should().Be(7);
    }

    [Fact]
    public async Task Idle_session_moves_to_laneforge_and_resumes_on_enter()
    {
        var output = await HandOffAndResumeAsync();

        if (OperatingSystem.IsWindows())
        {
            output.Should().Contain("fake claude interrupted");
        }
    }

    [Fact]
    public async Task Ignored_interrupt_kills_claude_and_restores_the_console_mode()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "The Ctrl+C stop runs only on Windows.");

        var output = await HandOffAndResumeAsync(("FAKE_CLAUDE_IGNORE_INTERRUPT", "1"));

        output.Should().Contain("fake claude ignored interrupt");
        var modes = Regex.Matches(output, "fake claude console mode (-?\\d+)").Select(match => match.Groups[1].Value).ToArray();
        modes.Should().HaveCount(2);
        modes[0].Should().NotBe("0").And.NotBe("-1");
        modes[1].Should().Be(modes[0]);
    }

    [Fact]
    public async Task Missing_plugin_fails_with_the_install_command()
    {
        Directory.Delete(_plugin, true);

        await using var cli = Start(["launch", "claude-code"]);

        (await cli.WaitForExitAsync(Token)).Should().Be(1);
        cli.Output.Should().Contain("hooks install claude-code");
    }

    public void Dispose() => TestDirectory.Delete(_root);

    private async Task<string> HandOffAndResumeAsync(params (string Name, string Value)[] variables)
    {
        var session = Guid.NewGuid().ToString();
        var exited = false;
        using var host = new StubLiveHost(_discovery, Decide);
        await using var cli = Start(["launch", "claude-code", "--session-id", session], variables);

        await cli.WaitForOutputAsync(text => text.Contains("Claude session moved to Laneforge. Press Enter to bring it back here."), Token);
        await cli.WriteLineAsync("");
        await cli.WaitForOutputAsync(text => text.Contains($"\"--resume\",\"{session}\"]"), Token);
        await cli.WriteLineAsync("exit 7");

        (await cli.WaitForExitAsync(Token)).Should().Be(7);
        host.Requests.Should().OnlyContain(request => request.Path == "/api/live/claude-code/launcher");
        return cli.Output;

        string Decide(StubRequest request)
        {
            using var report = JsonDocument.Parse(request.Body);
            var phase = report.RootElement.GetProperty("phase").GetString();
            exited |= phase == "exited";
            var decision = phase switch
            {
                "running" when !exited => "stop",
                "exited" => "moved",
                "return" => "returned",
                _ => "run"
            };
            return $$"""{"decision":"{{decision}}"}""";
        }
    }

    private InteractiveCliProcess Start(string[] arguments, params (string Name, string Value)[] variables)
    {
        var environment = new Dictionary<string, string>
        {
            ["LANEFORGE_DATA_DIR"] = Path.Combine(_root, "data"),
            ["LANEFORGE_HOOK_FILE"] = _discovery,
            ["PATH"] = Path.GetDirectoryName(FakeAgentExecutables.Claude) + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH")
        };
        foreach (var (name, value) in variables)
        {
            environment[name] = value;
        }

        return InteractiveCliProcess.Start(arguments, environment, _work);
    }
}
