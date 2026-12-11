using System.Text;
using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Host.Features.Events.Services;
using Laneforge.Host.Features.Share;

namespace Laneforge.Host.IntegrationTests.Tests.LiveSessions;

public sealed class LiveSessionHooksTests
{
    private string Cwd { get; set; } = "/tmp/live-session";
    private const string Marker = "The user sent this message through Laneforge.";

    private static readonly string SessionStartOutput =
        JsonSerializer.Serialize(ShareFileTool.SessionStartOutput, LaneforgeJsonContext.Default.HookOutputContract);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task DiscoveryFile_Should_BeOwnerOnlyAndRemovedOnStop_When_HostRuns()
    {
        var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var path = server.DiscoveryFilePath;
        var discovery = await HookApi.ReadDiscoveryAsync(server, Token);

        discovery.Port.Should().Be(server.Port);
        discovery.Token.Should().NotBe(HostTestServer.Token).And.MatchRegex("^[0-9a-f]{64}$");
        if (!OperatingSystem.IsWindows())
        {
            File.GetUnixFileMode(path).Should().Be(UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        await server.DisposeAsync();

        File.Exists(path).Should().BeFalse();
    }

    [Fact]
    public async Task Tokens_Should_OnlyWorkOnTheirOwnRoutes()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);

        using var hookWithAppToken = await HookApi.PostAsync(server.Client, ApiRoutes.Hooks.ClaudeCodeStop, "s", Token);
        using var codexHookWithAppToken = await HookApi.PostAsync(server.Client, ApiRoutes.Hooks.CodexStop, "s", Token);
        using var appWithHookToken = await hookClient.GetAsync(ApiRoutes.Agents.Collection, Token);
        using var hookWithHookToken = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeStop, "s", Token);
        using var codexHookWithHookToken = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.CodexStop, "s", Token);

        hookWithAppToken.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        codexHookWithAppToken.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        appWithHookToken.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        hookWithHookToken.StatusCode.Should().Be(HttpStatusCode.NoContent);
        codexHookWithHookToken.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task CliAgents_Should_ReturnAgents_When_HookTokenIsUsed()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);

        using var response = await hookClient.GetAsync(ApiRoutes.Hooks.CliAgents, Token);
        var agents = await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.IReadOnlyListAgentSessionContract, Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        agents.Should().BeEmpty();
    }

    [Fact]
    public async Task CliAgentsCommand_Should_PrintAgentsFromRunningHost()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HookApi.ReadDiscoveryAsync(server, Token);
        var (_, session) = await CreateObservedSessionAsync(server);
        var environment = new Dictionary<string, string> { ["LANEFORGE_HOOK_FILE"] = server.DiscoveryFilePath };

        var result = await CliProcess.RunAsync(["agents", "--json"], environment, Token);

        result.ExitCode.Should().Be(0, result.Error);
        result.Error.Should().BeEmpty();
        var agents = JsonSerializer.Deserialize(result.Output, LaneforgeJsonContext.Default.IReadOnlyListAgentSessionContract)!;
        agents.Select(agent => agent.Id).Should().Contain(session.Id);
    }

    [Fact]
    public async Task CliAgentsCommand_Should_ReportHostError_When_TokenIsStale()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var discovery = await HookApi.ReadDiscoveryAsync(server, Token);
        var path = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N") + ".json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(
            path,
            JsonSerializer.Serialize(discovery with { Token = "stale" }, LaneforgeJsonContext.Default.DiscoveryFileContract),
            Token);
        try
        {
            var result = await CliProcess.RunAsync(["agents"], new Dictionary<string, string> { ["LANEFORGE_HOOK_FILE"] = path }, Token);

            result.ExitCode.Should().Be(1);
            result.Output.Should().BeEmpty();
            result.Error.Should().Be("Laneforge returned 401 Unauthorized." + Environment.NewLine);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task StopHook_Should_DeliverQueuedMessagesOnce_When_SessionIsConnected()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, session) = await CreateObservedSessionAsync(server);
        session.IsConnected.Should().BeFalse();

        using (var start = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionStart, externalId, Token))
        {
            start.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        using var first = await AgentApi.PostMessageAsync(server.Client, session.Id, "Run the tests", Token);
        using var second = await AgentApi.PostMessageAsync(server.Client, session.Id, "Then commit", Token);
        var queued = (await second.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;
        using var stop = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeStop, externalId, Token);
        var output = (await stop.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.ClaudeStopHookOutputContract, Token))!;
        using var again = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeStop, externalId, Token);
        await File.AppendAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, Cwd, externalId),
            ObservedLogs.ClaudeStopHookFeedback(externalId, Cwd, output.Reason),
            Token);
        var events = await AgentApi.WaitForEventsAsync(
            server.Client,
            session.Id,
            list => list.Count(agentEvent => agentEvent.Kind == AgentEventKindContract.Prompt) == 3,
            Token);
        var delivered = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);

        first.StatusCode.Should().Be(HttpStatusCode.Accepted);
        queued.IsConnected.Should().BeTrue();
        queued.QueuedMessages.Select(message => message.Text).Should().Equal("Run the tests", "Then commit");
        output.Decision.Should().Be("block");
        output.Reason.Should().StartWith(Marker).And.Contain("Run the tests").And.Contain("Then commit");
        again.StatusCode.Should().Be(HttpStatusCode.NoContent);
        events.Where(agentEvent => agentEvent.Kind == AgentEventKindContract.Prompt).Select(agentEvent => agentEvent.Text)
            .Should().Equal("Look around", "Run the tests", "Then commit");
        delivered.QueuedMessages.Should().BeEmpty();
    }

    [Fact]
    public async Task QueueChanges_Should_IncreaseRevisionOncePerChange_When_MessagesAreQueuedAndCancelled()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, session) = await CreateObservedSessionAsync(server);
        (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionStart, externalId, Token)).Dispose();
        var connected = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.Id == session.Id && candidate.IsConnected, Token);

        using var first = await AgentApi.PostMessageAsync(server.Client, session.Id, "Run the tests", Token);
        var firstQueued = (await first.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;
        using var second = await AgentApi.PostMessageAsync(server.Client, session.Id, "Then commit", Token);
        var secondQueued = (await second.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;
        using var cancel = await server.Client.DeleteAsync(
            AgentApi.Route(ApiRoutes.Agents.QueuedMessage, session.Id).Replace("{messageId}", secondQueued.QueuedMessages[1].Id.ToString()),
            Token);
        var cancelled = (await cancel.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;
        var stored = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);

        firstQueued.Revision.Should().Be(connected.Revision + 1);
        secondQueued.Revision.Should().Be(firstQueued.Revision + 1);
        cancelled.Revision.Should().Be(secondQueued.Revision + 1);
        cancelled.QueuedMessages.Should().HaveCount(1);
        stored.Revision.Should().Be(cancelled.Revision);
    }

    [Fact]
    public async Task CodexStopHook_Should_DeliverQueuedMessageAndParseItFromRollout()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, session) = await CreateObservedCodexSessionAsync(server);
        using var start = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.CodexSessionStart, externalId, Token);
        using var send = await AgentApi.PostMessageAsync(server.Client, session.Id, "Run the Codex tests", Token);
        using var stop = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.CodexStop, externalId, Token);
        var output = (await stop.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.CodexStopHookOutputContract, Token))!;
        using var again = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.CodexStop, externalId, Token);
        await File.AppendAllTextAsync(
            ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, externalId),
            ObservedLogs.CodexMessage("user", $"<hook_prompt hook_run_id=\"stop:2:/tmp/hooks.json\">{output.Reason}</hook_prompt>"),
            Token);
        var events = await AgentApi.WaitForEventsAsync(
            server.Client,
            session.Id,
            list => list.Count(agentEvent => agentEvent.Kind == AgentEventKindContract.Prompt) == 2,
            Token);

        start.StatusCode.Should().Be(HttpStatusCode.OK);
        send.StatusCode.Should().Be(HttpStatusCode.Accepted);
        output.Decision.Should().Be("block");
        output.Reason.Should().EndWith("Run the Codex tests");
        again.StatusCode.Should().Be(HttpStatusCode.NoContent);
        events.Where(agentEvent => agentEvent.Kind == AgentEventKindContract.Prompt).Select(agentEvent => agentEvent.Text)
            .Should().Equal("Look around", "Run the Codex tests");
    }

    [Fact]
    public async Task CodexSessionEndHook_Should_DisconnectSessionAndRejectNewMessages()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, session) = await CreateObservedCodexSessionAsync(server);
        using var start = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.CodexSessionStart, externalId, Token);
        using var end = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.CodexSessionEnd, externalId, Token);
        using var send = await AgentApi.PostMessageAsync(server.Client, session.Id, "Hello?", Token);

        start.StatusCode.Should().Be(HttpStatusCode.OK);
        end.StatusCode.Should().Be(HttpStatusCode.NoContent);
        send.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(send, Token)).ErrorCode.Should().Be(ErrorCodes.AgentNotManaged);
    }

    [Fact]
    public async Task LiveSessions_Should_KeepClaudeAndCodexQueuesApart_When_ExternalIdsMatch()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var externalId = Guid.NewGuid().ToString();
        var (_, claude) = await CreateObservedSessionAsync(server, externalId);
        var (_, codex) = await CreateObservedCodexSessionAsync(server, externalId);
        (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionStart, externalId, Token)).Dispose();
        (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.CodexSessionStart, externalId, Token)).Dispose();
        (await AgentApi.PostMessageAsync(server.Client, claude.Id, "Claude only", Token)).Dispose();
        (await AgentApi.PostMessageAsync(server.Client, codex.Id, "Codex only", Token)).Dispose();

        using var claudeStop = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeStop, externalId, Token);
        using var codexStop = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.CodexStop, externalId, Token);
        var claudeOutput = (await claudeStop.Content.ReadFromJsonAsync(
            LaneforgeJsonContext.Default.ClaudeStopHookOutputContract,
            Token))!;
        var codexOutput = (await codexStop.Content.ReadFromJsonAsync(
            LaneforgeJsonContext.Default.CodexStopHookOutputContract,
            Token))!;

        claudeOutput.Reason.Should().EndWith("Claude only").And.NotContain("Codex only");
        codexOutput.Reason.Should().EndWith("Codex only").And.NotContain("Claude only");
    }

    [Fact]
    public async Task CancelMessage_Should_RemoveQueuedMessage_When_NotDeliveredYet()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, session) = await CreateObservedSessionAsync(server);
        (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionStart, externalId, Token)).Dispose();
        using var send = await AgentApi.PostMessageAsync(server.Client, session.Id, "Never mind", Token);
        var messageId = (await send.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!
            .QueuedMessages.Single().Id;
        var route = AgentApi.Route(ApiRoutes.Agents.QueuedMessage, session.Id).Replace("{messageId}", messageId.ToString());

        using var cancel = await server.Client.DeleteAsync(route, Token);
        using var cancelAgain = await server.Client.DeleteAsync(route, Token);
        using var stop = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeStop, externalId, Token);

        cancel.StatusCode.Should().Be(HttpStatusCode.OK);
        (await cancel.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!
            .QueuedMessages.Should().BeEmpty();
        cancelAgain.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(cancelAgain, Token)).ErrorCode.Should().Be(ErrorCodes.AgentMessageNotFound);
        stop.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task SendMessage_Should_Return409_When_SessionEnded()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, session) = await CreateObservedSessionAsync(server);
        (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionStart, externalId, Token)).Dispose();
        (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionEnd, externalId, Token)).Dispose();

        using var send = await AgentApi.PostMessageAsync(server.Client, session.Id, "Hello?", Token);

        send.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(send, Token)).ErrorCode.Should().Be(ErrorCodes.AgentNotManaged);
        (await AgentApi.GetSessionAsync(server.Client, session.Id, Token)).IsConnected.Should().BeFalse();
    }

    [Fact]
    public async Task WaitHook_Should_ReturnMessage_When_MessageArrivesWhileWaiting()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, session) = await CreateObservedSessionAsync(server);
        var superseded = HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeWait, externalId, Token);
        await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.Id == session.Id && candidate.IsConnected, Token);
        var waiting = HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeWait, externalId, Token);
        using var gone = await superseded;

        using var send = await AgentApi.PostMessageAsync(server.Client, session.Id, "Wake up", Token);
        using var woken = await waiting;

        gone.StatusCode.Should().Be(HttpStatusCode.Gone);
        woken.StatusCode.Should().Be(HttpStatusCode.OK);
        (await woken.Content.ReadAsStringAsync(Token)).Should().StartWith(Marker).And.EndWith("Wake up");
    }

    [Fact]
    public async Task WaitHook_Should_Return204_When_NoMessageArrivesInTime()
    {
        var timeProvider = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var waitTimeout = TimeSpan.FromMinutes(5);
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?> { ["LiveSessionOptions:WaitTimeout"] = waitTimeout.ToString() },
            Token,
            HostTestServer.WithTimeProvider(timeProvider));
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, _) = await CreateObservedSessionAsync(server);

        using var response = await timeProvider.AdvanceUntilCompletedAsync(
            HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeWait, externalId, Token),
            waitTimeout,
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task WaitHook_Should_Return404_When_SessionIsNotImported()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);

        using var response = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeWait, "terminal-only", Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.HookSessionNotImported);
    }

    [Fact]
    public async Task Hooks_Should_IgnoreTerminalSession_When_ItIsNotImported()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        using var repository = GitTestRepository.Create();
        await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var externalId = Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, repository.Path, externalId),
            ObservedLogs.ClaudeUser(externalId, repository.Path, "Look around"),
            Token);
        await server.ScanObservedSessionsAsync(Token);

        using var start = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionStart, externalId, Token);
        using var permission = await hookClient.PostAsync(
            "/api/hooks/claude-code/pending-input",
            JsonContent($$"""{"session_id":"{{externalId}}","hook_event_name":"PermissionRequest","tool_name":"Bash","tool_input":{"command":"ls"} }"""),
            Token);
        var agents = await AgentApi.ListSessionsAsync(server.Client, Token);
        var inputs = await PendingInputApi.ListAsync(server.Client, Token);

        start.StatusCode.Should().Be(HttpStatusCode.OK);
        permission.StatusCode.Should().Be(HttpStatusCode.NoContent);
        agents.Should().BeEmpty();
        inputs.Should().BeEmpty();
    }

    [Fact]
    public async Task HookCommand_Should_PrintBlockDecision_When_MessageIsQueued()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HookApi.ReadDiscoveryAsync(server, Token);
        var (externalId, session) = await CreateObservedSessionAsync(server);
        var environment = new Dictionary<string, string> { ["LANEFORGE_HOOK_FILE"] = server.DiscoveryFilePath };
        var input = $$"""{"session_id":"{{externalId}}","cwd":"{{Cwd}}","hook_event_name":"Stop","stop_hook_active":false}""";

        var started = await RunClaudeHookAsync("session-start", input, environment);
        using var send = await AgentApi.PostMessageAsync(server.Client, session.Id, "From the app", Token);
        var stop = await RunClaudeHookAsync("stop", input, environment);
        var empty = await RunClaudeHookAsync("stop", input, environment);

        started.Should().Be((0, SessionStartOutput, string.Empty));
        stop.ExitCode.Should().Be(0);
        var output = JsonSerializer.Deserialize(stop.Output, LaneforgeJsonContext.Default.ClaudeStopHookOutputContract)!;
        output.Decision.Should().Be("block");
        output.Reason.Should().EndWith("From the app");
        empty.Should().Be((0, string.Empty, string.Empty));
    }

    [Fact]
    public async Task HookCommand_Should_ExitTwoWithMessageOnStderr_When_WaitIsWoken()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HookApi.ReadDiscoveryAsync(server, Token);
        var (externalId, session) = await CreateObservedSessionAsync(server);
        var environment = new Dictionary<string, string> { ["LANEFORGE_HOOK_FILE"] = server.DiscoveryFilePath };
        var input = $$"""{"session_id":"{{externalId}}","cwd":"{{Cwd}}"}""";

        var waiting = RunClaudeHookAsync("wait", input, environment);
        await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.Id == session.Id && candidate.IsConnected, Token);
        using var send = await AgentApi.PostMessageAsync(server.Client, session.Id, "Ping from Laneforge", Token);
        var result = await waiting;

        result.ExitCode.Should().Be(2);
        result.Output.Should().BeEmpty();
        result.Error.Should().StartWith(Marker).And.Contain("Ping from Laneforge");
    }

    [Fact]
    public async Task HookCommand_Should_DoNothing_When_HostIsNotRunning()
    {
        var environment = new Dictionary<string, string>
        {
            ["LANEFORGE_HOOK_FILE"] = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"), "hook.json")
        };

        var result = await RunClaudeHookAsync("stop", """{"session_id":"s"}""", environment);

        result.Should().Be((0, string.Empty, string.Empty));
    }

    [Fact]
    public async Task CodexHookCommand_Should_PrintBlockDecisionAndStaySilentWithoutHost()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HookApi.ReadDiscoveryAsync(server, Token);
        var (externalId, session) = await CreateObservedCodexSessionAsync(server);
        var environment = new Dictionary<string, string> { ["LANEFORGE_HOOK_FILE"] = server.DiscoveryFilePath };
        var input = (await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "Fixtures", "Codex", "codex-stop-hook.json"),
            Token)).Replace("__SESSION_ID__", externalId, StringComparison.Ordinal);

        var started = await RunCodexHookAsync("session-start", input, environment);
        using var send = await AgentApi.PostMessageAsync(server.Client, session.Id, "From the app", Token);
        var stop = await RunCodexHookAsync("stop", input, environment);
        var missing = await RunCodexHookAsync(
            "stop",
            input,
            new Dictionary<string, string> { ["LANEFORGE_HOOK_FILE"] = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()) });

        started.Should().Be((0, SessionStartOutput, string.Empty));
        stop.ExitCode.Should().Be(0);
        var output = JsonSerializer.Deserialize(stop.Output, LaneforgeJsonContext.Default.CodexStopHookOutputContract)!;
        output.Decision.Should().Be("block");
        output.Reason.Should().EndWith("From the app");
        missing.Should().Be((0, string.Empty, string.Empty));
    }

    [Fact]
    public async Task HookCommand_Should_DoNothing_When_EventIsUnknown()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HookApi.ReadDiscoveryAsync(server, Token);
        var environment = new Dictionary<string, string> { ["LANEFORGE_HOOK_FILE"] = server.DiscoveryFilePath };

        var claude = await RunClaudeHookAsync("unknown", """{"session_id":"s"}""", environment);
        var codex = await RunCodexHookAsync("wait", """{"session_id":"s"}""", environment);

        claude.Should().Be((0, string.Empty, string.Empty));
        codex.Should().Be((0, string.Empty, string.Empty));
    }

    [Fact]
    public async Task HookCommand_Should_WriteSessionFile_When_SessionStarts()
    {
        var directory = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var sessionFile = Path.Combine(directory, "session.json");
        var environment = new Dictionary<string, string>
        {
            ["LANEFORGE_HOOK_FILE"] = Path.Combine(directory, "hook.json"),
            ["LANEFORGE_CLAUDE_SESSION_FILE"] = sessionFile
        };
        const string input = """{"session_id":"started","cwd":"/tmp/live-session"}""";
        try
        {
            var result = await RunClaudeHookAsync("session-start", input, environment);

            result.Should().Be((0, string.Empty, string.Empty));
            (await File.ReadAllTextAsync(sessionFile, Token)).Should().Be(input);
            if (!OperatingSystem.IsWindows())
            {
                File.GetUnixFileMode(sessionFile).Should().Be(UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task HookCommand_Should_ExitSilently_When_WaitIsSuperseded()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HookApi.ReadDiscoveryAsync(server, Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, session) = await CreateObservedSessionAsync(server);
        var environment = new Dictionary<string, string> { ["LANEFORGE_HOOK_FILE"] = server.DiscoveryFilePath };

        var waiting = RunClaudeHookAsync("wait", $$"""{"session_id":"{{externalId}}","cwd":"{{Cwd}}"}""", environment);
        await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.Id == session.Id && candidate.IsConnected, Token);
        var newer = HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeWait, externalId, Token);
        var result = await waiting;
        using var release = await AgentApi.PostMessageAsync(server.Client, session.Id, "Release", Token);
        using var released = await newer;

        result.Should().Be((0, string.Empty, string.Empty));
        released.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task HookCommand_Should_StopWaiting_When_HostStaysAwayForTheWaitTime()
    {
        var environment = new Dictionary<string, string>
        {
            ["LANEFORGE_HOOK_FILE"] = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"), "hook.json"),
            ["LANEFORGE_HOOK_WAIT_SECONDS"] = "0"
        };

        var result = await RunClaudeHookAsync("wait", """{"session_id":"s"}""", environment);

        result.Should().Be((0, string.Empty, string.Empty));
    }

    [Fact]
    public async Task CodexHookCommand_Should_DisconnectSession_When_SessionEnds()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HookApi.ReadDiscoveryAsync(server, Token);
        var (externalId, session) = await CreateObservedCodexSessionAsync(server);
        var environment = new Dictionary<string, string> { ["LANEFORGE_HOOK_FILE"] = server.DiscoveryFilePath };
        var input = $$"""{"session_id":"{{externalId}}","cwd":"{{Cwd}}"}""";

        var started = await RunCodexHookAsync("session-start", input, environment);
        var ended = await RunCodexHookAsync("session-end", input, environment);
        using var send = await AgentApi.PostMessageAsync(server.Client, session.Id, "Hello?", Token);

        started.Should().Be((0, SessionStartOutput, string.Empty));
        ended.Should().Be((0, string.Empty, string.Empty));
        send.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task PermissionHook_Should_ReturnExplicitAppDecisionOnce()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, _) = await CreateObservedSessionAsync(server);

        var waiting = hookClient.PostAsync(
            "/api/hooks/claude-code/pending-input",
            JsonContent($$"""{"session_id":"{{externalId}}","hook_event_name":"PermissionRequest","tool_name":"Bash","tool_input":{"command":"printf hello"} }"""),
            Token);
        var id = await WaitForPendingInputAsync(server);
        using var answer = await server.Client.PostAsync(
            $"/api/pending-inputs/{id}/answer",
            JsonContent("""{"decision":"Allow"}"""),
            Token);
        using var response = await waiting;
        using var output = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Token));

        answer.StatusCode.Should().Be(HttpStatusCode.OK);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        output.RootElement.GetProperty("hookSpecificOutput").GetProperty("decision").GetProperty("behavior")
            .GetString().Should().Be("allow");
    }

    [Fact]
    public async Task PermissionHook_Should_PublishOpenInput_When_HookIsStillWaiting()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, _) = await CreateObservedSessionAsync(server);
        using var subscription = server.GetRequiredService<ServerEventBroadcaster>().Subscribe();

        var waiting = hookClient.PostAsync(
            "/api/hooks/claude-code/pending-input",
            JsonContent($$"""{"session_id":"{{externalId}}","hook_event_name":"PermissionRequest","tool_name":"Bash","tool_input":{"command":"printf hello"} }"""),
            Token);
        var published = await Eventually.WaitForAsync(
            () => Task.FromResult(ReadPendingInputs(subscription)),
            inputs => inputs.Count > 0,
            _ => "No pending input was published.",
            TimeSpan.FromSeconds(10),
            TimeSpan.FromMilliseconds(50),
            Token);

        waiting.IsCompleted.Should().BeFalse();
        published.Should().ContainSingle().Which.Status.Should().Be(PendingInputStatusContract.Open);
        using var answer = await server.Client.PostAsync(
            $"/api/pending-inputs/{published[0].Id}/answer",
            JsonContent("""{"decision":"Allow"}"""),
            Token);
        using var response = await waiting;
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PermissionHook_Should_ClearWhenTerminalRunsTheTool()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, _) = await CreateObservedSessionAsync(server);
        const string route = "/api/hooks/claude-code/pending-input";

        var waiting = hookClient.PostAsync(
            route,
            JsonContent($$"""{"session_id":"{{externalId}}","hook_event_name":"PermissionRequest","tool_name":"Bash","tool_input":{"command":"printf hello"} }"""),
            Token);
        await WaitForPendingInputAsync(server);

        using var unrelated = await hookClient.PostAsync(
            route,
            JsonContent($$"""{"session_id":"{{externalId}}","hook_event_name":"PostToolUse","tool_name":"Bash","tool_input":{"command":"printf other"} }"""),
            Token);
        waiting.IsCompleted.Should().BeFalse();

        using var completed = await hookClient.PostAsync(
            route,
            JsonContent($$"""{"session_id":"{{externalId}}","hook_event_name":"PostToolUse","tool_name":"Bash","tool_input":{"command":"printf hello"} }"""),
            Token);
        using var response = await waiting;

        completed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Launcher_Should_RequireConfirmedTerminalExitAndReleaseOwnershipBack()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, session) = await CreateObservedSessionAsync(server);
        var launchId = Guid.NewGuid();

        async Task<string> Update(string phase, int pid, Guid id)
        {
            using var response = await hookClient.PostAsync(
                ApiRoutes.Hooks.ClaudeCodeLauncher,
                JsonContent($$"""{"phase":"{{phase}}","sessionId":"{{externalId}}","launchId":"{{id}}","pid":{{pid}}}"""),
                Token);
            return await response.Content.ReadAsStringAsync(Token);
        }

        (await Update("running", Environment.ProcessId, launchId)).Should().Be("run");
        using var request = await AgentApi.PostContinueAsync(server.Client, session.Id, false, Token);
        request.StatusCode.Should().Be(HttpStatusCode.OK);
        (await Update("running", Environment.ProcessId, launchId)).Should().Be("stop");
        (await Update("exited", Environment.ProcessId, launchId)).Should().Be("blocked");
        (await AgentApi.GetSessionAsync(server.Client, session.Id, Token)).Kind.Should().Be(AgentSessionKindContract.Observed);

        var (anotherExternalId, anotherSession) = await CreateObservedSessionAsync(server);
        externalId = anotherExternalId;
        const int exitedPid = int.MaxValue;
        (await Update("running", exitedPid, launchId)).Should().Be("run");
        using var secondRequest = await AgentApi.PostContinueAsync(server.Client, anotherSession.Id, false, Token);
        secondRequest.StatusCode.Should().Be(HttpStatusCode.OK);
        (await Update("exited", exitedPid, Guid.NewGuid())).Should().Be("blocked");
        (await Update("exited", exitedPid, launchId)).Should().Be("moved");
        (await AgentApi.GetSessionAsync(server.Client, anotherSession.Id, Token)).Kind.Should().Be(AgentSessionKindContract.Managed);
        (await Update("return", exitedPid, launchId)).Should().Be("returned");
        (await AgentApi.GetSessionAsync(server.Client, anotherSession.Id, Token)).Kind.Should().Be(AgentSessionKindContract.Observed);
    }

    private static StringContent JsonContent(string body) => new(body, Encoding.UTF8, "application/json");

    private static Task<(int ExitCode, string Output, string Error)> RunClaudeHookAsync(
        string hookEvent,
        string input,
        IReadOnlyDictionary<string, string> environment) =>
        CliProcess.RunAsync(["hook", "claude", hookEvent], environment, Token, input);

    private static Task<(int ExitCode, string Output, string Error)> RunCodexHookAsync(
        string hookEvent,
        string input,
        IReadOnlyDictionary<string, string> environment) =>
        CliProcess.RunAsync(["hook", "codex", hookEvent], environment, Token, input);

    private static List<PendingInputContract> ReadPendingInputs(ServerEventSubscription subscription)
    {
        List<PendingInputContract> inputs = [];
        while (subscription.TryRead(out var item))
        {
            if (item.EventType == ServerEventTypes.PendingInputUpdated)
            {
                inputs.Add(JsonSerializer.Deserialize(item.Data, LaneforgeJsonContext.Default.PendingInputContract)!);
            }
        }

        return inputs;
    }

    private static async Task<Guid> WaitForPendingInputAsync(HostTestServer server) =>
        await Eventually.WaitForAsync(
            async () =>
            {
                using var response = await server.Client.GetAsync("/api/pending-inputs", Token);
                using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Token));
                return payload.RootElement.GetArrayLength() == 0
                    ? Guid.Empty
                    : payload.RootElement[0].GetProperty("id").GetGuid();
            },
            id => id != Guid.Empty,
            _ => "The pending input did not appear.",
            TimeSpan.FromSeconds(5),
            TimeSpan.FromMilliseconds(50),
            Token);

    private async Task<(string ExternalId, AgentSessionContract Session)> CreateObservedSessionAsync(
        HostTestServer server,
        string? externalId = null)
    {
        Cwd = await server.ObservedWorkspaceAsync(Token);
        externalId ??= Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, Cwd, externalId),
            ObservedLogs.ClaudeUser(externalId, Cwd, "Look around"),
            Token);
        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == externalId, Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => list.Count == 1, Token);
        return (externalId, session);
    }

    private async Task<(string ExternalId, AgentSessionContract Session)> CreateObservedCodexSessionAsync(
        HostTestServer server,
        string? externalId = null)
    {
        Cwd = await server.ObservedWorkspaceAsync(Token);
        externalId ??= Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, externalId),
            ObservedLogs.CodexMeta(externalId, Cwd) + ObservedLogs.CodexMessage("user", "Look around"),
            Token);
        var session = await AgentApi.WaitForSessionAsync(
            server.Client,
            candidate => candidate.Vendor == AgentVendorContract.Codex && candidate.ExternalSessionId == externalId,
            Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => list.Count == 1, Token);
        return (externalId, session);
    }
}
