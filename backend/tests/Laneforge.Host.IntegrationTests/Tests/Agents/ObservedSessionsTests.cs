using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class ObservedSessionsTests
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(15);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetAgents_Should_ListObservedClaudeSessionInRepository_When_LogAppearsInWorktree()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("terminal", "feature/terminal");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        await HostApi.SetDiscoveryAsync(server.Client, true, Token);
        var sessionId = Guid.NewGuid().ToString();
        var log = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, lanePath, sessionId);

        await File.WriteAllTextAsync(
            log,
            ObservedLogs.ClaudeUser(sessionId, lanePath, "Refactor the parser")
            + ObservedLogs.ClaudeAssistant(sessionId, lanePath, "On it.")
            + ObservedLogs.ClaudeCost(sessionId, 0.12),
            Token);
        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);
        var events = await AgentApi.GetEventsAsync(server.Client, session.Id, Token);

        session.Kind.Should().Be(AgentSessionKindContract.Observed);
        session.Vendor.Should().Be(AgentVendorContract.ClaudeCode);
        session.RepositoryId.Should().Be(registered.Id);
        session.LaneId.Should().BeNull();
        session.Cwd.Should().Be(lanePath);
        session.Status.Should().Be(AgentSessionStatusContract.Running);
        session.Title.Should().Be("Refactor the parser");
        session.TotalCostUsd.Should().Be(0.12);
        session.IsLive.Should().BeFalse();
        events.Select(agentEvent => (agentEvent.Kind, agentEvent.Text))
            .Should().Equal((AgentEventKindContract.Prompt, "Refactor the parser"), (AgentEventKindContract.Text, "On it."));
    }

    [Fact]
    public async Task GetAgents_Should_ResolveExternalWorktreeAddedAfterRepositoryRegistration()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        await HostApi.SetDiscoveryAsync(server.Client, true, Token);
        var lanePath = repository.AddWorktree("late-terminal", "feature/late-terminal");
        var sessionId = Guid.NewGuid().ToString();

        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, lanePath, sessionId),
            ObservedLogs.ClaudeUser(sessionId, lanePath, "Resolve the live worktree"),
            Token);
        var session = await AgentApi.WaitForSessionAsync(
            server.Client,
            candidate => candidate.ExternalSessionId == sessionId,
            Token);

        session.RepositoryId.Should().Be(registered.Id);
        session.LaneId.Should().BeNull();
        session.Cwd.Should().Be(lanePath);
    }

    [Fact]
    public async Task ObservedSession_Should_StoreAndPushOnlyNewEvents_When_LogGrows()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var sessionId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        var log = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, sessionId);
        await File.WriteAllTextAsync(log, ObservedLogs.ClaudeUser(sessionId, cwd, "First"), Token);
        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => list.Count == 1, Token);
        using var stream = await server.Client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);
        using var reader = new ServerSentEventReader(await stream.Content.ReadAsStreamAsync(Token));
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.Ready, WaitTimeout, Token);

        await File.AppendAllTextAsync(log, ObservedLogs.ClaudeAssistant(sessionId, cwd, "Second"), Token);
        var pushed = await reader.ReadUntilAsync(
            serverEvent => serverEvent.Type == ServerEventTypes.AgentEvent
                           && JsonSerializer.Deserialize(serverEvent.Data, LaneforgeJsonContext.Default.AgentEventContract)!.SessionId == session.Id,
            WaitTimeout,
            Token);
        var events = await AgentApi.GetEventsAsync(server.Client, session.Id, Token);

        JsonSerializer.Deserialize(pushed.Data, LaneforgeJsonContext.Default.AgentEventContract)!.Text.Should().Be("Second");
        events.Select(agentEvent => agentEvent.Text).Should().Equal("First", "Second");
        session.RepositoryId.Should().NotBeNull();
    }

    [Fact]
    public async Task ObservedSession_Should_BumpRevisionOnlyOnRealChange_When_LogIsRescanned()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var sessionId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        var log = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, sessionId);
        await File.WriteAllTextAsync(log, ObservedLogs.ClaudeUser(sessionId, cwd, "First"), Token);
        var created = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);
        await AgentApi.WaitForEventsAsync(server.Client, created.Id, list => list.Count == 1, Token);
        using var stream = await server.Client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);
        using var reader = new ServerSentEventReader(await stream.Content.ReadAsStreamAsync(Token));
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.Ready, WaitTimeout, Token);
        var settled = await AgentApi.GetSessionAsync(server.Client, created.Id, Token);

        await server.ScanObservedSessionsAsync(Token);
        var unchanged = await AgentApi.GetSessionAsync(server.Client, created.Id, Token);
        await File.AppendAllTextAsync(log, ObservedLogs.ClaudeAssistant(sessionId, cwd, "Second"), Token);
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.AgentEvent, WaitTimeout, Token);
        var changed = await AgentApi.GetSessionAsync(server.Client, created.Id, Token);

        unchanged.Revision.Should().Be(settled.Revision);
        changed.Revision.Should().Be(settled.Revision + 1);
    }

    [Fact]
    public async Task ObservedSession_Should_KeepArchive_When_LogGrowsAfterArchive()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var sessionId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        var log = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, sessionId);
        await File.WriteAllTextAsync(log, ObservedLogs.ClaudeUser(sessionId, cwd, "First"), Token);
        File.SetLastWriteTimeUtc(log, DateTime.UtcNow.AddMinutes(-30));
        var created = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);
        using var archive = await server.Client.PostAsync(AgentApi.Route(ApiRoutes.Agents.Archive, created.Id), null, Token);
        using var stream = await server.Client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);
        using var reader = new ServerSentEventReader(await stream.Content.ReadAsStreamAsync(Token));
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.Ready, WaitTimeout, Token);

        await File.AppendAllTextAsync(log, ObservedLogs.ClaudeAssistant(sessionId, cwd, "Second"), Token);
        var pushed = await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.AgentUpdated, WaitTimeout, Token);
        var stored = await AgentApi.GetSessionAsync(server.Client, created.Id, Token);

        var update = JsonSerializer.Deserialize(pushed.Data, LaneforgeJsonContext.Default.AgentSessionContract)!;
        archive.StatusCode.Should().Be(HttpStatusCode.OK);
        update.ArchivedAt.Should().NotBeNull();
        update.Revision.Should().Be(stored.Revision);
        stored.ArchivedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task GetAgents_Should_ListObservedCodexSession_When_RolloutAppears()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        await HostApi.SetDiscoveryAsync(server.Client, true, Token);
        var threadId = Guid.NewGuid().ToString();

        await File.WriteAllTextAsync(
            ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, threadId),
            ObservedLogs.CodexMeta(threadId, Path.Combine(repository.Path, "src"))
            + ObservedLogs.CodexMessage("user", "Add tests")
            + ObservedLogs.CodexMessage("assistant", "Added."),
            Token);
        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == threadId, Token);
        var events = await AgentApi.GetEventsAsync(server.Client, session.Id, Token);

        session.Vendor.Should().Be(AgentVendorContract.Codex);
        session.RepositoryId.Should().Be(registered.Id);
        session.Title.Should().Be("Add tests");
        events.Select(agentEvent => agentEvent.Kind).Should().Equal(AgentEventKindContract.Prompt, AgentEventKindContract.Text);
    }

    [Fact]
    public async Task ObservedSession_Should_BeStopped_When_LogIsOlderThanActiveWindow()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var sessionId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        var log = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, sessionId);
        await File.WriteAllTextAsync(log, ObservedLogs.ClaudeUser(sessionId, cwd, "Old work"), Token);
        File.SetLastWriteTimeUtc(log, DateTime.UtcNow.AddMinutes(-30));

        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);

        session.Status.Should().Be(AgentSessionStatusContract.Stopped);
    }

    [Fact]
    public async Task ObservedClaudeSession_Should_GoIdleAndRunningAgain_When_TurnEndsAndNextPromptArrives()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var sessionId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        var log = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, sessionId);
        await File.WriteAllTextAsync(
            log,
            ObservedLogs.ClaudeUser(sessionId, cwd, "Fix it") + ObservedLogs.ClaudeBash(sessionId, cwd, "toolu_1", "ls"),
            Token);

        var running = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);
        await File.AppendAllTextAsync(log, ObservedLogs.ClaudeFinalAssistant(sessionId, cwd, "Done."), Token);
        var idle = await AgentApi.WaitForSessionAsync(
            server.Client,
            candidate => candidate.ExternalSessionId == sessionId && candidate.Status == AgentSessionStatusContract.Idle,
            Token);
        await File.AppendAllTextAsync(log, ObservedLogs.ClaudeUser(sessionId, cwd, "Next"), Token);
        var again = await AgentApi.WaitForSessionAsync(
            server.Client,
            candidate => candidate.ExternalSessionId == sessionId && candidate.Status == AgentSessionStatusContract.Running,
            Token);

        running.Status.Should().Be(AgentSessionStatusContract.Running);
        idle.Status.Should().Be(AgentSessionStatusContract.Idle);
        again.Id.Should().Be(running.Id);
    }

    [Fact]
    public async Task ObservedClaudeSession_Should_BeIdle_When_TurnIsInterrupted()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var sessionId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, sessionId),
            ObservedLogs.ClaudeUser(sessionId, cwd, "Count")
            + ObservedLogs.ClaudeAssistant(sessionId, cwd, "one two")
            + ObservedLogs.ClaudeInterrupt(sessionId, cwd),
            Token);

        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);
        var events = await AgentApi.GetEventsAsync(server.Client, session.Id, Token);

        session.Status.Should().Be(AgentSessionStatusContract.Idle);
        events.Select(agentEvent => agentEvent.Text).Should().Equal("Count", "one two");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ObservedCodexSession_Should_BeIdle_When_TurnCompletesOrIsAborted(bool aborted)
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var threadId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        await File.WriteAllTextAsync(
            ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, threadId),
            ObservedLogs.CodexMeta(threadId, cwd)
            + ObservedLogs.CodexTaskStarted()
            + ObservedLogs.CodexMessage("user", "Add tests")
            + (aborted ? ObservedLogs.CodexTurnAborted() : ObservedLogs.CodexMessage("assistant", "Added.") + ObservedLogs.CodexTaskComplete()),
            Token);

        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == threadId, Token);

        session.Status.Should().Be(AgentSessionStatusContract.Idle);
    }

    [Fact]
    public async Task ObservedCodexSession_Should_BeRunning_When_TaskStartedWithoutEnd()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var threadId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        await File.WriteAllTextAsync(
            ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, threadId),
            ObservedLogs.CodexMeta(threadId, cwd)
            + ObservedLogs.CodexMessage("assistant", "Done.")
            + ObservedLogs.CodexTaskComplete()
            + ObservedLogs.CodexTaskStarted(),
            Token);

        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == threadId, Token);

        session.Status.Should().Be(AgentSessionStatusContract.Running);
    }

    [Theory]
    [InlineData(10, AgentSessionStatusContract.Idle)]
    [InlineData(45, AgentSessionStatusContract.Stopped)]
    public async Task ObservedSession_Should_ExpireIdleOnlyAfterIdleWindow_When_TurnEnded(int ageMinutes, AgentSessionStatusContract expected)
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var sessionId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        await ObservedLogs.WriteOldLogAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, sessionId),
            ObservedLogs.ClaudeUser(sessionId, cwd, "Fix it") + ObservedLogs.ClaudeFinalAssistant(sessionId, cwd, "Done."),
            TimeSpan.FromMinutes(ageMinutes),
            Token);

        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);

        session.Status.Should().Be(expected);
    }

    [Fact]
    public async Task ObservedSession_Should_StayIdle_When_HostRestartsAndLogGrowsWithoutTurnMarker()
    {
        using var repository = GitTestRepository.Create();
        var shared = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Dictionary<string, string?> settings = new()
        {
            ["StoreOptions:DatabasePath"] = Path.Combine(shared, "laneforge.db"),
            ["ObservedSessionsOptions:ClaudeProjectsPath"] = Path.Combine(shared, "projects"),
            ["ObservedSessionsOptions:CodexSessionsPath"] = Path.Combine(shared, "codex")
        };
        var sessionId = Guid.NewGuid().ToString();
        var log = ObservedLogs.ClaudeLogPath(Path.Combine(shared, "projects"), repository.Path, sessionId);
        await File.WriteAllTextAsync(
            log,
            ObservedLogs.ClaudeUser(sessionId, repository.Path, "Fix it") + ObservedLogs.ClaudeFinalAssistant(sessionId, repository.Path, "Done."),
            Token);

        try
        {
            await using (var first = await HostTestServer.StartAsync(settings, Token))
            {
                await HostApi.RegisterAsync(first.Client, repository.Path, Token);
                await HostApi.SetDiscoveryAsync(first.Client, true, Token);
                (await AgentApi.WaitForSessionAsync(first.Client, candidate => candidate.ExternalSessionId == sessionId, Token))
                    .Status.Should().Be(AgentSessionStatusContract.Idle);
            }

            await File.AppendAllTextAsync(log, ObservedLogs.ClaudeCustomTitle(sessionId, "Renamed"), Token);
            await using var second = await HostTestServer.StartAsync(settings, Token);
            var session = await AgentApi.WaitForSessionAsync(
                second.Client,
                candidate => candidate.ExternalSessionId == sessionId && candidate.Title == "Renamed",
                Token);

            session.Status.Should().Be(AgentSessionStatusContract.Idle);
        }
        finally
        {
            Directory.Delete(shared, recursive: true);
        }
    }

    [Fact]
    public async Task ObservedSession_Should_NotBeCreated_When_LogBelongsToManagedSession()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var managed = await AgentApi.StartAsync(server.Client, registered.Id, "managed", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, managed.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var externalId = (await AgentApi.GetSessionAsync(server.Client, managed.Id, Token)).ExternalSessionId!;
        var log = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, managed.Cwd, externalId);
        await HostApi.SetDiscoveryAsync(server.Client, true, Token);
        var marker = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, repository.Path, "marker-session");

        await File.WriteAllTextAsync(log, ObservedLogs.ClaudeUser(externalId, managed.Cwd, "hello"), Token);
        await File.WriteAllTextAsync(marker, ObservedLogs.ClaudeUser("marker-session", repository.Path, "marker"), Token);
        await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == "marker-session", Token);

        var sessions = await AgentApi.ListSessionsAsync(server.Client, Token);
        sessions.Should().HaveCount(2);
        sessions.Should().ContainSingle(candidate => candidate.ExternalSessionId == externalId)
            .Which.Kind.Should().Be(AgentSessionKindContract.Managed);
    }

    [Fact]
    public async Task ObservedSession_Should_NotDuplicateEvents_When_HostRestarts()
    {
        var shared = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Dictionary<string, string?> settings = new()
        {
            ["StoreOptions:DatabasePath"] = Path.Combine(shared, "laneforge.db"),
            ["ObservedSessionsOptions:ClaudeProjectsPath"] = Path.Combine(shared, "projects"),
            ["ObservedSessionsOptions:CodexSessionsPath"] = Path.Combine(shared, "codex")
        };
        var sessionId = Guid.NewGuid().ToString();
        using var repository = GitTestRepository.Create();
        var log = ObservedLogs.ClaudeLogPath(Path.Combine(shared, "projects"), repository.Path, sessionId);

        try
        {
            Guid agentId;
            await using (var first = await HostTestServer.StartAsync(settings, Token))
            {
                await HostApi.RegisterAsync(first.Client, repository.Path, Token);
                await HostApi.SetDiscoveryAsync(first.Client, true, Token);
                await File.WriteAllTextAsync(log, ObservedLogs.ClaudeUser(sessionId, repository.Path, "Before restart"), Token);
                agentId = (await AgentApi.WaitForSessionAsync(first.Client, candidate => candidate.ExternalSessionId == sessionId, Token)).Id;
            }

            await File.AppendAllTextAsync(log, ObservedLogs.ClaudeAssistant(sessionId, repository.Path, "After restart"), Token);
            await using var second = await HostTestServer.StartAsync(settings, Token);
            var events = await AgentApi.WaitForEventsAsync(second.Client, agentId, list => list.Count >= 2, Token);
            await second.ScanObservedSessionsAsync(Token);
            events = await AgentApi.GetEventsAsync(second.Client, agentId, Token);

            events.Select(agentEvent => agentEvent.Text).Should().Equal("Before restart", "After restart");
            (await AgentApi.ListSessionsAsync(second.Client, Token)).Should().ContainSingle();
        }
        finally
        {
            Directory.Delete(shared, recursive: true);
        }
    }

    [Fact]
    public async Task ObservedSession_Should_NotAdvanceCursor_When_LogIsTruncatedAmbiguously()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var sessionId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        var log = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, sessionId);
        var originalAssistant = new string('x', 1000);
        await File.WriteAllTextAsync(
            log,
            ObservedLogs.ClaudeUser(sessionId, cwd, "Original")
            + ObservedLogs.ClaudeAssistant(sessionId, cwd, originalAssistant),
            Token);
        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => list.Count == 2, Token);

        await File.WriteAllTextAsync(
            log,
            ObservedLogs.ClaudeUser(sessionId, cwd, "Original")
            + ObservedLogs.ClaudeAssistant(sessionId, cwd, "New"),
            Token);
        await server.ScanObservedSessionsAsync(Token);
        var events = await AgentApi.GetEventsAsync(server.Client, session.Id, Token);

        events.Select(agentEvent => agentEvent.Text).Should().Equal("Original", originalAssistant);
    }

    [Fact]
    public async Task ObservedSession_Should_Return409NotManaged_When_SendingOrStopping()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var sessionId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, sessionId),
            ObservedLogs.ClaudeUser(sessionId, cwd, "Look only"),
            Token);
        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);

        using var message = await AgentApi.PostMessageAsync(server.Client, session.Id, "hi", Token);
        using var stop = await server.Client.PostAsync(AgentApi.Route(ApiRoutes.Agents.Stop, session.Id), null, Token);

        foreach (var response in new[] { message, stop })
        {
            response.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.AgentNotManaged);
        }
    }
}
