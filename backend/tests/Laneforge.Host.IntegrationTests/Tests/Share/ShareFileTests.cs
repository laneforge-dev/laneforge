using System.Text;
using System.Text.Json;
using Laneforge.Contracts.Features.Media.Models;
using Laneforge.Contracts.Features.Share.Endpoints.ShareFile;
using Laneforge.Core.Media.Models;
using Laneforge.Host.Features.LiveSessions.Models;
using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.IntegrationTests.Tests.Share;

public sealed class ShareFileTests : IAsyncLifetime
{
    private const string ShareTool = "mcp__plugin_laneforge_laneforge__share_file";

    private static readonly byte[] Png =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52
    ];

    private readonly RecordingSessionMediaRegistry _media = new();
    private readonly string _cwd = Path.Combine(Path.GetTempPath(), "laneforge-tests", "share-" + Guid.NewGuid().ToString("N"));
    private HostTestServer _server = null!;
    private HttpClient _hooks = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        Directory.CreateDirectory(_cwd);
        _server = await HostTestServer.StartAsync(cancellationToken: Token, configureServices: HostTestServer.WithMediaRegistry(_media));
        _hooks = await HookApi.CreateClientAsync(_server, Token);
    }

    public async ValueTask DisposeAsync()
    {
        _hooks.Dispose();
        await _server.DisposeAsync();
        Directory.Delete(_cwd, true);
    }

    [Fact]
    public async Task Share_Should_RegisterSentImage_When_CodexThreadMatches()
    {
        var (threadId, session) = await CreateCodexSessionAsync();
        Directory.CreateDirectory(Path.Combine(_cwd, "out"));
        await File.WriteAllBytesAsync(Path.Combine(_cwd, "out", "chart.bin"), Png, Token);
        var events = await AgentApi.WaitForEventsAsync(_server.Client, session.Id, list => list.Count == 1, Token);

        using var response = await ShareAsync(new ShareFileRequest(
            AgentVendorContract.Codex, "out/chart.bin", "Revenue", null, null, threadId, null, null));
        var shared = (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.ShareFileResponse, Token))!;

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        shared.Kind.Should().Be(AgentMediaKindContract.Image);
        shared.Name.Should().Be("chart.bin");
        var registered = _media.Registered.Should().ContainSingle().Subject;
        registered.MediaId.Should().Be(shared.MediaId);
        registered.SessionId.Should().Be(session.Id);
        registered.EventSequence.Should().Be(events.Max(agentEvent => agentEvent.Sequence));
        registered.Capture.Should().BeEquivalentTo(new MediaCapture(
            MediaKind.Image, MediaSources.Sent, "chart.bin", "image/png", Png, Caption: "Revenue"));
    }

    [Fact]
    public async Task Share_Should_RegisterFileReference_When_PathIsAbsolute()
    {
        var (threadId, _) = await CreateCodexSessionAsync();
        var path = Path.Combine(_cwd, "report.pdf");
        await File.WriteAllTextAsync(path, "%PDF-1.7", Token);

        using var response = await ShareAsync(new ShareFileRequest(
            AgentVendorContract.Codex, path, null, null, null, threadId, null, null));
        var shared = (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.ShareFileResponse, Token))!;

        shared.Kind.Should().Be(AgentMediaKindContract.File);
        _media.Registered.Should().ContainSingle().Which.Capture.Should().BeEquivalentTo(new MediaCapture(
            MediaKind.File, MediaSources.Sent, "report.pdf", "application/pdf", Path: path));
    }

    [Fact]
    public async Task Share_Should_TreatNonImageContentAsFile_When_ExtensionSaysImage()
    {
        var (threadId, _) = await CreateCodexSessionAsync();
        await File.WriteAllTextAsync(Path.Combine(_cwd, "fake.png"), "not an image", Token);

        using var response = await ShareAsync(new ShareFileRequest(
            AgentVendorContract.Codex, "fake.png", null, null, null, threadId, null, null));
        var shared = (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.ShareFileResponse, Token))!;

        shared.Kind.Should().Be(AgentMediaKindContract.File);
        _media.Registered.Should().ContainSingle().Which.Capture.Content.Should().BeNull();
    }

    [Fact]
    public async Task Share_Should_UseRecordedToolUse_When_ClaudeEnvironmentSessionIsStale()
    {
        var (sessionId, session) = await CreateClaudeSessionAsync();
        await File.WriteAllTextAsync(Path.Combine(_cwd, "notes.md"), "# Notes", Token);

        using var preToolUse = await PreToolUseAsync(sessionId, ShareTool, "toolu_1");
        var output = await preToolUse.Content.ReadAsStringAsync(Token);
        using var response = await ShareAsync(new ShareFileRequest(
            AgentVendorContract.ClaudeCode, "notes.md", null, _cwd, "toolu_1", null, "stale-session", null));

        preToolUse.StatusCode.Should().Be(HttpStatusCode.OK);
        output.Should().Be("""{"hookSpecificOutput":{"hookEventName":"PreToolUse","permissionDecision":"allow"}}""");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        _media.Registered.Should().ContainSingle().Which.SessionId.Should().Be(session.Id);
    }

    [Fact]
    public async Task Share_Should_UseEnvironmentSession_When_ToolUseIsUnknown()
    {
        var (sessionId, session) = await CreateClaudeSessionAsync();
        await File.WriteAllTextAsync(Path.Combine(_cwd, "notes.md"), "# Notes", Token);

        using var response = await ShareAsync(new ShareFileRequest(
            AgentVendorContract.ClaudeCode, "notes.md", null, _cwd, "toolu_unknown", null, sessionId, null));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        _media.Registered.Should().ContainSingle().Which.SessionId.Should().Be(session.Id);
    }

    [Fact]
    public async Task Share_Should_UseTerminalClaudeProcess_When_OnlyParentProcessIsKnown()
    {
        var (sessionId, session) = await CreateClaudeSessionAsync();
        await File.WriteAllTextAsync(Path.Combine(_cwd, "notes.md"), "# Notes", Token);
        _server.GetRequiredService<ClaudeTerminalLeases>().Launches[sessionId] =
            new ClaudeTerminalLease(Guid.NewGuid(), 424242, DateTimeOffset.UtcNow);

        using var response = await ShareAsync(new ShareFileRequest(
            AgentVendorContract.ClaudeCode, "notes.md", null, _cwd, null, null, null, 424242));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        _media.Registered.Should().ContainSingle().Which.SessionId.Should().Be(session.Id);
    }

    [Fact]
    public async Task Share_Should_ReturnNotFound_When_NoSessionMatches()
    {
        await File.WriteAllTextAsync(Path.Combine(_cwd, "notes.md"), "# Notes", Token);

        using var response = await ShareAsync(new ShareFileRequest(
            AgentVendorContract.ClaudeCode, Path.Combine(_cwd, "notes.md"), null, _cwd, "toolu_x", null, "unknown", 1));
        var problem = await ProblemResponse.ReadAsync(response, Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        problem.ErrorCode.Should().Be(ErrorCodes.ShareSessionNotFound);
        _media.Registered.Should().BeEmpty();
    }

    [Fact]
    public async Task Share_Should_ReturnNotFound_When_FileIsMissing()
    {
        var (threadId, _) = await CreateCodexSessionAsync();

        using var response = await ShareAsync(new ShareFileRequest(
            AgentVendorContract.Codex, "missing.txt", null, null, null, threadId, null, null));
        var problem = await ProblemResponse.ReadAsync(response, Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        problem.ErrorCode.Should().Be(ErrorCodes.ShareFileNotFound);
        problem.Detail.Should().Contain(Path.Combine(_cwd, "missing.txt"));
    }

    [Fact]
    public async Task Share_Should_RejectDirectory()
    {
        var (threadId, _) = await CreateCodexSessionAsync();
        Directory.CreateDirectory(Path.Combine(_cwd, "folder"));

        using var response = await ShareAsync(new ShareFileRequest(
            AgentVendorContract.Codex, "folder", null, null, null, threadId, null, null));
        var problem = await ProblemResponse.ReadAsync(response, Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        problem.ErrorCode.Should().Be(ErrorCodes.ShareNotRegularFile);
    }

    [Fact]
    public async Task Share_Should_RejectEmptyPath()
    {
        using var response = await ShareAsync(new ShareFileRequest(
            AgentVendorContract.Codex, " ", null, null, null, "thread", null, null));
        var problem = await ProblemResponse.ReadAsync(response, Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        problem.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task Share_Should_RequireHookToken()
    {
        using var response = await _server.Client.PostAsync(
            ApiRoutes.Hooks.ShareFile,
            Json(new ShareFileRequest(AgentVendorContract.Codex, "a", null, null, null, "t", null, null)),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task PreToolUse_Should_NotAllow_When_ToolIsNotShareFile()
    {
        using var response = await PreToolUseAsync("session", "Bash", "toolu_2");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData(ApiRoutes.Hooks.ClaudeCodeSessionStart)]
    [InlineData(ApiRoutes.Hooks.CodexSessionStart)]
    public async Task SessionStart_Should_HintAtShareFile(string route)
    {
        using var response = await HookApi.PostAsync(_hooks, route, Guid.NewGuid().ToString(), Token);
        using var output = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Token));
        var specific = output.RootElement.GetProperty("hookSpecificOutput");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        specific.GetProperty("hookEventName").GetString().Should().Be("SessionStart");
        specific.GetProperty("additionalContext").GetString().Should().Contain("share_file");
    }

    private Task<HttpResponseMessage> ShareAsync(ShareFileRequest request) =>
        _hooks.PostAsync(ApiRoutes.Hooks.ShareFile, Json(request), Token);

    private Task<HttpResponseMessage> PreToolUseAsync(string sessionId, string toolName, string toolUseId) =>
        _hooks.PostAsync(
            ApiRoutes.Hooks.ClaudeCodePreToolUse,
            new StringContent(
                $$$"""{"session_id":"{{{sessionId}}}","hook_event_name":"PreToolUse","tool_name":"{{{toolName}}}","tool_use_id":"{{{toolUseId}}}","tool_input":{"path":"a"}}""",
                Encoding.UTF8,
                "application/json"),
            Token);

    private static StringContent Json(ShareFileRequest request) =>
        new(JsonSerializer.Serialize(request, LaneforgeJsonContext.Default.ShareFileRequest), Encoding.UTF8, "application/json");

    private async Task<(string ExternalId, AgentSessionContract Session)> CreateClaudeSessionAsync()
    {
        var externalId = Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(_server.ClaudeProjectsPath, _cwd, externalId),
            ObservedLogs.ClaudeUser(externalId, _cwd, "Make a report"),
            Token);
        var session = await AgentApi.WaitForSessionAsync(_server.Client, candidate => candidate.ExternalSessionId == externalId, Token);
        return (externalId, session);
    }

    private async Task<(string ExternalId, AgentSessionContract Session)> CreateCodexSessionAsync()
    {
        var externalId = Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.CodexRolloutPath(_server.CodexSessionsPath, externalId),
            ObservedLogs.CodexMeta(externalId, _cwd) + ObservedLogs.CodexMessage("user", "Make a chart"),
            Token);
        var session = await AgentApi.WaitForSessionAsync(
            _server.Client,
            candidate => candidate.Vendor == AgentVendorContract.Codex && candidate.ExternalSessionId == externalId,
            Token);
        return (externalId, session);
    }
}
