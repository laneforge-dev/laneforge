namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class ContinueAgentTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ContinueAgent_Should_MakeIdleObservedSessionManagedAndKeepEvents_When_LogIsOld()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var sessionId = Guid.NewGuid().ToString();
        var observed = await WriteOldClaudeLogAsync(server, repository.Path, sessionId, "Earlier work");

        using var response = await AgentApi.PostContinueAsync(server.Client, observed.Id, false, Token);
        var continued = await ReadSessionAsync(response);
        var events = await AgentApi.GetEventsAsync(server.Client, observed.Id, Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        continued.Id.Should().Be(observed.Id);
        continued.Kind.Should().Be(AgentSessionKindContract.Managed);
        continued.Status.Should().Be(AgentSessionStatusContract.Stopped);
        continued.ExternalSessionId.Should().Be(sessionId);
        continued.RepositoryId.Should().Be(registered.Id);
        continued.LaneId.Should().BeNull();
        continued.Cwd.Should().Be(repository.Path);
        continued.Mode.Should().NotBeNull();
        events.Select(agentEvent => agentEvent.Text).Should().Equal("Earlier work");
    }

    [Fact]
    public async Task SendAgentMessage_Should_ResumeVendorSession_When_ObservedSessionWasContinued()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var sessionId = Guid.NewGuid().ToString();
        var observed = await WriteOldClaudeLogAsync(server, repository.Path, sessionId, "Earlier work");
        using var continueResponse = await AgentApi.PostContinueAsync(server.Client, observed.Id, false, Token);

        using var response = await AgentApi.PostMessageAsync(server.Client, observed.Id, "keep going", Token);
        var events = await AgentApi.WaitForEventsAsync(server.Client, observed.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var after = await AgentApi.GetSessionAsync(server.Client, observed.Id, Token);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        after.Kind.Should().Be(AgentSessionKindContract.Managed);
        after.ExternalSessionId.Should().Be(sessionId);
        after.Status.Should().Be(AgentSessionStatusContract.Idle);
        events.Where(agentEvent => agentEvent.Kind == AgentEventKindContract.Prompt).Select(agentEvent => agentEvent.Text)
            .Should().Equal("Earlier work", "keep going");
    }

    [Fact]
    public async Task ContinueAgent_Should_UseLaneforgeLane_When_SessionCwdIsLaneWorktree()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var managed = await AgentApi.StartAsync(server.Client, registered.Id, "shared-lane", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, managed.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var observed = await WriteOldClaudeLogAsync(server, managed.Cwd, Guid.NewGuid().ToString(), "Terminal work");

        using var response = await AgentApi.PostContinueAsync(server.Client, observed.Id, false, Token);
        var continued = await ReadSessionAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        continued.RepositoryId.Should().Be(registered.Id);
        continued.LaneId.Should().Be(managed.LaneId);
    }

    [Fact]
    public async Task ContinueAgent_Should_Return409SessionActive_When_LogChangedRecently()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var sessionId = Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, "/tmp/busy", sessionId),
            ObservedLogs.ClaudeUser(sessionId, "/tmp/busy", "Busy"),
            Token);
        var observed = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);

        using var response = await AgentApi.PostContinueAsync(server.Client, observed.Id, false, Token);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.AgentSessionActive);
        (await AgentApi.GetSessionAsync(server.Client, observed.Id, Token)).Kind.Should().Be(AgentSessionKindContract.Observed);
    }

    [Fact]
    public async Task ContinueAgent_Should_TakeOverActiveSession_When_TerminalClosedIsConfirmed()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var sessionId = Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, "/tmp/confirmed", sessionId),
            ObservedLogs.ClaudeUser(sessionId, "/tmp/confirmed", "Confirmed"),
            Token);
        var observed = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);

        using var response = await AgentApi.PostContinueAsync(server.Client, observed.Id, true, Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadSessionAsync(response)).Kind.Should().Be(AgentSessionKindContract.Managed);
    }

    [Fact]
    public async Task ObservedIngestor_Should_LeaveContinuedSessionAlone_When_LogKeepsChanging()
    {
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?> { ["ObservedSessionsOptions:ActiveWindow"] = "00:00:01" },
            Token);
        var sessionId = Guid.NewGuid().ToString();
        var log = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, "/tmp/handover", sessionId);
        await File.WriteAllTextAsync(log, ObservedLogs.ClaudeUser(sessionId, "/tmp/handover", "Before"), Token);
        var observed = await AgentApi.WaitForSessionAsync(
            server.Client,
            candidate => candidate.ExternalSessionId == sessionId && candidate.Status == AgentSessionStatusContract.Running,
            Token);
        using var response = await AgentApi.PostContinueAsync(server.Client, observed.Id, true, Token);

        await File.AppendAllTextAsync(log, ObservedLogs.ClaudeAssistant(sessionId, "/tmp/handover", "After"), Token);
        await Task.Delay(TimeSpan.FromSeconds(2), Token);
        var marker = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, "/tmp/marker", "marker-session");
        await File.WriteAllTextAsync(marker, ObservedLogs.ClaudeUser("marker-session", "/tmp/marker", "marker"), Token);
        await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == "marker-session", Token);
        var after = await AgentApi.GetSessionAsync(server.Client, observed.Id, Token);
        var events = await AgentApi.GetEventsAsync(server.Client, observed.Id, Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        after.Kind.Should().Be(AgentSessionKindContract.Managed);
        after.Status.Should().Be(AgentSessionStatusContract.Stopped);
        events.Select(agentEvent => agentEvent.Text).Should().Equal("Before");
    }

    [Fact]
    public async Task ContinueAgent_Should_Return404_When_AgentIsUnknown()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await AgentApi.PostContinueAsync(server.Client, Guid.NewGuid(), true, Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.AgentNotFound);
    }

    [Fact]
    public async Task ContinueAgent_Should_Return409AlreadyManaged_When_AgentIsManaged()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var managed = await AgentApi.StartAsync(server.Client, registered.Id, "managed", "hello", Token);

        using var response = await AgentApi.PostContinueAsync(server.Client, managed.Id, true, Token);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.AgentAlreadyManaged);
    }

    [Fact]
    public async Task ContinueAgent_Should_MakeIdleObservedCodexSessionManaged_When_RolloutIsOld()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var threadId = Guid.NewGuid().ToString();
        var observed = await WriteOldCodexLogAsync(server, repository.Path, threadId, "Earlier work");

        using var response = await AgentApi.PostContinueAsync(server.Client, observed.Id, false, Token);
        var continued = await ReadSessionAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        continued.Id.Should().Be(observed.Id);
        continued.Vendor.Should().Be(AgentVendorContract.Codex);
        continued.Kind.Should().Be(AgentSessionKindContract.Managed);
        continued.Status.Should().Be(AgentSessionStatusContract.Stopped);
        continued.ExternalSessionId.Should().Be(threadId);
        continued.RepositoryId.Should().Be(registered.Id);
    }

    [Fact]
    public async Task SendAgentMessage_Should_ResumeCodexThread_When_ObservedCodexSessionWasContinued()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var threadId = Guid.NewGuid().ToString();
        var observed = await WriteOldCodexLogAsync(server, repository.Path, threadId, "Earlier work");
        using var continueResponse = await AgentApi.PostContinueAsync(server.Client, observed.Id, false, Token);

        using var response = await AgentApi.PostMessageAsync(server.Client, observed.Id, "keep going", Token);
        var events = await AgentApi.WaitForEventsAsync(server.Client, observed.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var after = await AgentApi.GetSessionAsync(server.Client, observed.Id, Token);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        after.Kind.Should().Be(AgentSessionKindContract.Managed);
        after.ExternalSessionId.Should().Be(threadId);
        after.Status.Should().Be(AgentSessionStatusContract.Idle);
        events.Where(agentEvent => agentEvent.Kind == AgentEventKindContract.Prompt).Select(agentEvent => agentEvent.Text)
            .Should().Equal("Earlier work", "keep going");
        events.Should().Contain(agentEvent => agentEvent.Text == "echo: keep going");
    }

    [Fact]
    public async Task ContinueAgent_Should_ForkActiveCodexSession_WithoutTerminalConfirmation()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        const string threadId = "active-writer-thread";
        var observed = await WriteCodexLogAsync(server, repository.Path, threadId, "Busy");

        using var continuedResponse = await AgentApi.PostContinueAsync(server.Client, observed.Id, false, Token);
        using var sendResponse = await AgentApi.PostMessageAsync(server.Client, observed.Id, "keep going", Token);
        await AgentApi.WaitForEventsAsync(server.Client, observed.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var after = await AgentApi.GetSessionAsync(server.Client, observed.Id, Token);

        continuedResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        sendResponse.StatusCode.Should().Be(HttpStatusCode.Accepted);
        after.Kind.Should().Be(AgentSessionKindContract.Managed);
        after.ExternalSessionId.Should().Be("forked-active-writer-thread");
        after.Status.Should().Be(AgentSessionStatusContract.Idle);
    }

    [Fact]
    public async Task ContinueAgent_Should_TakeOverActiveCodexSession_When_TerminalClosedIsConfirmed()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var threadId = Guid.NewGuid().ToString();
        var observed = await WriteCodexLogAsync(server, repository.Path, threadId, "Confirmed");

        using var response = await AgentApi.PostContinueAsync(server.Client, observed.Id, true, Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadSessionAsync(response)).Kind.Should().Be(AgentSessionKindContract.Managed);
    }

    private static async Task<AgentSessionContract> WriteOldClaudeLogAsync(
        HostTestServer server,
        string cwd,
        string sessionId,
        string prompt)
    {
        var log = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, sessionId);
        await File.WriteAllTextAsync(log, ObservedLogs.ClaudeUser(sessionId, cwd, prompt), Token);
        File.SetLastWriteTimeUtc(log, DateTime.UtcNow.AddMinutes(-30));
        return await AgentApi.WaitForSessionAsync(
            server.Client,
            candidate => candidate.ExternalSessionId == sessionId && candidate.Status == AgentSessionStatusContract.Stopped,
            Token);
    }

    private static async Task<AgentSessionContract> WriteCodexLogAsync(
        HostTestServer server,
        string cwd,
        string threadId,
        string prompt)
    {
        await File.WriteAllTextAsync(
            ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, threadId),
            ObservedLogs.CodexMeta(threadId, cwd) + ObservedLogs.CodexMessage("user", prompt),
            Token);
        return await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == threadId, Token);
    }

    private static async Task<AgentSessionContract> WriteOldCodexLogAsync(
        HostTestServer server,
        string cwd,
        string threadId,
        string prompt)
    {
        var log = ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, threadId);
        await File.WriteAllTextAsync(log, ObservedLogs.CodexMeta(threadId, cwd) + ObservedLogs.CodexMessage("user", prompt), Token);
        File.SetLastWriteTimeUtc(log, DateTime.UtcNow.AddMinutes(-30));
        return await AgentApi.WaitForSessionAsync(
            server.Client,
            candidate => candidate.ExternalSessionId == threadId && candidate.Status == AgentSessionStatusContract.Stopped,
            Token);
    }

    private static async Task<AgentSessionContract> ReadSessionAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;
}
