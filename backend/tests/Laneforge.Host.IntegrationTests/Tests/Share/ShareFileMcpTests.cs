using System.Text.Json;
using Laneforge.Core.Media.Models;
using Laneforge.Host.Features.LiveSessions.Models;
using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.IntegrationTests.Tests.Share;

public sealed class ShareFileMcpTests : IAsyncLifetime
{
    private const string Initialize =
        """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"test","version":"1"}}}""";

    private const string Initialized = """{"jsonrpc":"2.0","method":"notifications/initialized"}""";

    private readonly RecordingSessionMediaRegistry _media = new();
    private readonly string _cwd = Path.Combine(Path.GetTempPath(), "laneforge-tests", "mcp-" + Guid.NewGuid().ToString("N"));
    private HostTestServer _server = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        Directory.CreateDirectory(_cwd);
        _server = await HostTestServer.StartAsync(cancellationToken: Token, configureServices: HostTestServer.WithMediaRegistry(_media));
        await HookApi.ReadDiscoveryAsync(_server, Token);
    }

    public async ValueTask DisposeAsync()
    {
        await _server.DisposeAsync();
        Directory.Delete(_cwd, true);
    }

    [Fact]
    public async Task CodexMcp_Should_ShareFileThroughRunningHost()
    {
        var threadId = Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.CodexRolloutPath(_server.CodexSessionsPath, threadId),
            ObservedLogs.CodexMeta(threadId, _cwd) + ObservedLogs.CodexMessage("user", "Export it"),
            Token);
        var session = await AgentApi.WaitForSessionAsync(
            _server.Client,
            candidate => candidate.Vendor == AgentVendorContract.Codex && candidate.ExternalSessionId == threadId,
            Token);
        await File.WriteAllTextAsync(Path.Combine(_cwd, "export.csv"), "a,b", Token);

        var responses = await RunMcpAsync(
            "codex",
            $$$$"""{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"share_file","arguments":{"path":"export.csv","caption":"Data"},"_meta":{"threadId":"{{{{threadId}}}}","callId":"call_1"}}}""",
            new Dictionary<string, string>());

        var result = responses[1].RootElement.GetProperty("result");
        result.GetProperty("isError").GetBoolean().Should().BeFalse(result.ToString());
        result.GetProperty("content")[0].GetProperty("text").GetString().Should().Be("Shared export.csv with the user.");
        var registered = _media.Registered.Should().ContainSingle().Subject;
        result.GetProperty("structuredContent").GetProperty("mediaId").GetGuid().Should().Be(registered.MediaId);
        registered.SessionId.Should().Be(session.Id);
        registered.Capture.Should().BeEquivalentTo(new MediaCapture(
            MediaKind.File, MediaSources.Sent, "export.csv", "text/csv", Path: Path.Combine(_cwd, "export.csv"), Caption: "Data"));
    }

    [Fact]
    public async Task ClaudeMcp_Should_FindTerminalSessionByParentProcess()
    {
        var sessionId = await CreateClaudeSessionAsync();
        _server.GetRequiredService<ClaudeTerminalLeases>().Launches[sessionId] =
            new ClaudeTerminalLease(Guid.NewGuid(), Environment.ProcessId, DateTimeOffset.UtcNow);

        var responses = await RunMcpAsync(
            "claude",
            """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"share_file","arguments":{"path":"notes.md"},"_meta":{"claudecode/toolUseId":"toolu_unrecorded"}}}""",
            new Dictionary<string, string> { ["CLAUDE_CODE_SESSION_ID"] = "" });

        responses[1].RootElement.GetProperty("result").GetProperty("isError").GetBoolean().Should().BeFalse(responses[1].RootElement.ToString());
        _media.Registered.Should().ContainSingle().Which.Capture.Path.Should().Be(Path.Combine(_cwd, "notes.md"));
    }

    [Fact]
    public async Task ClaudeMcp_Should_UseToolUseRecordedByPreToolUseHook()
    {
        var sessionId = await CreateClaudeSessionAsync();
        var hook = await CliProcess.RunAsync(
            ["hook", "claude", "pre-tool-use"],
            HookEnvironment(),
            Token,
            $$$$"""{"session_id":"{{{{sessionId}}}}","hook_event_name":"PreToolUse","tool_name":"mcp__plugin_laneforge_laneforge__share_file","tool_use_id":"toolu_42","tool_input":{}}""");

        var responses = await RunMcpAsync(
            "claude",
            """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"share_file","arguments":{"path":"notes.md"},"_meta":{"claudecode/toolUseId":"toolu_42"}}}""",
            new Dictionary<string, string> { ["CLAUDE_CODE_SESSION_ID"] = "stale" });

        hook.ExitCode.Should().Be(0, hook.Error);
        hook.Output.Should().Be("""{"hookSpecificOutput":{"hookEventName":"PreToolUse","permissionDecision":"allow"}}""");
        responses[1].RootElement.GetProperty("result").GetProperty("isError").GetBoolean().Should().BeFalse(responses[1].RootElement.ToString());
        _media.Registered.Should().ContainSingle();
    }

    [Fact]
    public async Task ClaudeMcp_Should_ReturnToolError_When_FileIsMissing()
    {
        var sessionId = await CreateClaudeSessionAsync();

        var responses = await RunMcpAsync(
            "claude",
            """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"share_file","arguments":{"path":"missing.md"}}}""",
            new Dictionary<string, string> { ["CLAUDE_CODE_SESSION_ID"] = sessionId });
        var result = responses[1].RootElement.GetProperty("result");

        result.GetProperty("isError").GetBoolean().Should().BeTrue();
        result.GetProperty("content")[0].GetProperty("text").GetString().Should().Be($"No file exists at '{Path.Combine(_cwd, "missing.md")}'.");
    }

    private async Task<string> CreateClaudeSessionAsync()
    {
        var sessionId = Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(_server.ClaudeProjectsPath, _cwd, sessionId),
            ObservedLogs.ClaudeUser(sessionId, _cwd, "Write notes"),
            Token);
        await AgentApi.WaitForSessionAsync(_server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);
        await File.WriteAllTextAsync(Path.Combine(_cwd, "notes.md"), "# Notes", Token);
        return sessionId;
    }

    private Dictionary<string, string> HookEnvironment() => new() { ["LANEFORGE_HOOK_FILE"] = _server.DiscoveryFilePath };

    private async Task<IReadOnlyList<JsonDocument>> RunMcpAsync(string vendor, string call, IReadOnlyDictionary<string, string> extra)
    {
        var environment = HookEnvironment();
        foreach (var (key, value) in extra)
        {
            environment[key] = value;
        }

        var result = await CliProcess.RunAsync(["mcp", vendor], environment, Token, string.Join('\n', Initialize, Initialized, call) + "\n");
        result.ExitCode.Should().Be(0, result.Error);
        return [.. result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => JsonDocument.Parse(line))];
    }
}
