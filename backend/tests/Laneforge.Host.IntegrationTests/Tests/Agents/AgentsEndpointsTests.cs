using System.Text.Json;
using Laneforge.Contracts.Features.Agents.Endpoints.StartAgent;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Core.Abstraction.Store;
using Laneforge.Core.Agents.Models;
using Laneforge.Core.Store.Models;
using Laneforge.Host.Features.Agents.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class AgentsEndpointsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StartAgent_Should_CreateLaneAndStoreTurnEvents_When_RequestIsValid()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var session = await AgentApi.StartAsync(server.Client, registered.Id, "first-task", "hello", Token);
        var events = await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);

        session.Kind.Should().Be(AgentSessionKindContract.Managed);
        session.Vendor.Should().Be(AgentVendorContract.ClaudeCode);
        session.Mode.Should().Be("acceptEdits");
        session.Title.Should().Be("hello");
        session.LaneId.Should().NotBeNull();
        session.Cwd.Should().EndWith(Path.Combine("worktrees", $"repo-{registered.Id:N}", "first-task"));
        Directory.Exists(session.Cwd).Should().BeTrue();
        repository.Git(session.Cwd, "rev-parse", "--abbrev-ref", "HEAD").Trim().Should().Be("lf/first-task");
        events.Select(agentEvent => agentEvent.Kind).Should().ContainInOrder(
            AgentEventKindContract.Prompt,
            AgentEventKindContract.Status,
            AgentEventKindContract.Text,
            AgentEventKindContract.Usage,
            AgentEventKindContract.Status);
        events.Select(agentEvent => agentEvent.Sequence).Should().BeInAscendingOrder().And.OnlyHaveUniqueItems();
        events.Should().Contain(agentEvent => agentEvent.Kind == AgentEventKindContract.Text && agentEvent.Text == "echo: hello");

        var stored = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);
        stored.Status.Should().Be(AgentSessionStatusContract.Idle);
        stored.IsLive.Should().BeTrue();
        stored.ExternalSessionId.Should().StartWith("fake-session-");
        stored.TotalCostUsd.Should().BeApproximately(0.01, 0.0001);
    }

    [Fact]
    public async Task GetAgentEvents_Should_ReturnTailInAscendingOrder_When_BeforeIsGiven()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "tail", "hello", Token);
        var all = await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var route = AgentApi.Route(ApiRoutes.Agents.Events, session.Id);

        var tail = await server.Client.GetFromJsonAsync($"{route}?before=0&limit=2", LaneforgeJsonContext.Default.IReadOnlyListAgentEventContract, Token);
        var older = await server.Client.GetFromJsonAsync(
            $"{route}?before={tail![0].Sequence}&limit=2",
            LaneforgeJsonContext.Default.IReadOnlyListAgentEventContract,
            Token);
        using var both = await server.Client.GetAsync($"{route}?before=3&after=1", Token);

        tail.Select(agentEvent => agentEvent.Sequence).Should().Equal(all[^2].Sequence, all[^1].Sequence);
        older!.Select(agentEvent => agentEvent.Sequence).Should().Equal(all[^4].Sequence, all[^3].Sequence);
        both.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetAgentEvents_Should_OmitUsageLimitEvents()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var session = new AgentSession(
            Guid.NewGuid(),
            AgentSessionKind.Observed,
            AgentVendor.ClaudeCode,
            null,
            null,
            "external-id",
            "/repo",
            null,
            AgentSessionStatus.Idle,
            null,
            null,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow);
        await server.InScopeAsync(async services =>
        {
            var database = services.GetRequiredService<ILaneforgeDatabase>();
            database.AgentSessions.Add(session);
            database.AgentEvents.Add(
                session.Id,
                new AgentEvent(AgentEventKind.UsageLimits),
                DateTimeOffset.UtcNow);
            await database.SaveChangesAsync(Token);
        });

        var events = await AgentApi.GetEventsAsync(server.Client, session.Id, Token);

        events.Should().BeEmpty();
    }

    [Fact]
    public async Task SendAgentMessage_Should_RecordFileChangeAndAddCost_When_AgentWritesAFile()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "writer", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);

        using var response = await AgentApi.PostMessageAsync(server.Client, session.Id, "WRITE:notes.txt", Token);
        var events = await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 2, Token);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        events.Should().ContainSingle(agentEvent => agentEvent.Kind == AgentEventKindContract.FileChange)
            .Which.FilePath.Should().Be(Path.Combine(session.Cwd, "notes.txt"));
        File.Exists(Path.Combine(session.Cwd, "notes.txt")).Should().BeTrue();
        (await AgentApi.GetSessionAsync(server.Client, session.Id, Token)).TotalCostUsd.Should().BeApproximately(0.02, 0.0001);
    }

    [Fact]
    public async Task StopAgent_Should_MarkSessionStoppedAndNotLive_When_AgentIsRunning()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "stopper", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);

        var stopped = await AgentApi.StopAsync(server.Client, session.Id, Token);

        stopped.Status.Should().Be(AgentSessionStatusContract.Stopped);
        stopped.IsLive.Should().BeFalse();
    }

    [Fact]
    public async Task InterruptAgent_Should_EndTurnWithoutErrorAndKeepAgentLive_When_TurnIsRunning()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "interrupter", "SLOW", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => list.Any(e => e.Text == "working"), Token);

        await AgentApi.InterruptAsync(server.Client, session.Id, Token);
        var events = await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        using var sent = await AgentApi.PostMessageAsync(server.Client, session.Id, "after", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 2, Token);

        events.Should().NotContain(e => e.IsError);
        (await AgentApi.GetSessionAsync(server.Client, session.Id, Token)).IsLive.Should().BeTrue();
    }

    [Fact]
    public async Task SendAgentMessage_Should_ResumeSameVendorSession_When_ProcessWasStopped()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "resumer", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var before = await AgentApi.StopAsync(server.Client, session.Id, Token);

        using var response = await AgentApi.PostMessageAsync(server.Client, session.Id, "again", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 2, Token);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var after = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);
        after.ExternalSessionId.Should().Be(before.ExternalSessionId);
        after.Status.Should().Be(AgentSessionStatusContract.Idle);
        after.IsLive.Should().BeTrue();
    }

    [Fact]
    public async Task StartAgent_Should_StoreRetriesAndOneError_When_ApiCallsFail()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var session = await AgentApi.StartAsync(server.Client, registered.Id, "offline", "REPLAY:stream-api-give-up.jsonl", Token);
        var events = await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);

        events.Where(agentEvent => agentEvent.Kind == AgentEventKindContract.Retry)
            .Select(agentEvent => agentEvent.Text)
            .Should().Equal(
                "The API call failed. Retrying, attempt 1 of 2.",
                "The API call failed. Retrying, attempt 2 of 2.");
        events.Should().ContainSingle(agentEvent => agentEvent.Kind == AgentEventKindContract.Error)
            .Which.Text.Should().StartWith("API Error: Connection refused");
        (await AgentApi.GetSessionAsync(server.Client, session.Id, Token)).Status.Should().Be(AgentSessionStatusContract.Idle);
    }

    [Fact]
    public async Task StartAgent_Should_MarkSessionFailed_When_AgentProcessCrashes()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var session = await AgentApi.StartAsync(server.Client, registered.Id, "crasher", "CRASH please", Token);
        var events = await AgentApi.WaitForEventsAsync(
            server.Client,
            session.Id,
            list => list.Any(agentEvent => agentEvent.Status == AgentSessionStatusContract.Failed),
            Token);

        events.Should().Contain(agentEvent => agentEvent.Kind == AgentEventKindContract.Error && agentEvent.IsError);
        (await AgentApi.GetSessionAsync(server.Client, session.Id, Token)).Status.Should().Be(AgentSessionStatusContract.Failed);
    }

    [Fact]
    public async Task GetEvents_Should_StreamAgentEventsAndUpdates_When_AgentRuns()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        using var stream = await server.Client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);
        using var reader = new ServerSentEventReader(await stream.Content.ReadAsStreamAsync(Token));
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.Ready, TimeSpan.FromSeconds(15), Token);

        var session = await AgentApi.StartAsync(server.Client, registered.Id, "streamer", "hello", Token);
        var text = await reader.ReadUntilAsync(
            serverEvent => serverEvent.Type == ServerEventTypes.AgentEvent
                           && JsonSerializer.Deserialize(serverEvent.Data, LaneforgeJsonContext.Default.AgentEventContract)!.Kind
                           == AgentEventKindContract.Text,
            TimeSpan.FromSeconds(15),
            Token);
        var idle = await reader.ReadUntilAsync(
            serverEvent => serverEvent.Type == ServerEventTypes.AgentUpdated
                           && JsonSerializer.Deserialize(serverEvent.Data, LaneforgeJsonContext.Default.AgentSessionContract)!.Status
                           == AgentSessionStatusContract.Idle,
            TimeSpan.FromSeconds(15),
            Token);

        JsonSerializer.Deserialize(text.Data, LaneforgeJsonContext.Default.AgentEventContract)!.SessionId.Should().Be(session.Id);
        JsonSerializer.Deserialize(idle.Data, LaneforgeJsonContext.Default.AgentSessionContract)!.Id.Should().Be(session.Id);
    }

    [Fact]
    public async Task StartAgent_Should_Return400WithValidationErrors_When_RequestIsInvalid()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await AgentApi.PostStartAsync(
            server.Client,
            new StartAgentRequest(AgentVendorContract.ClaudeCode, Guid.Empty, "Bad Name", "", "yolo"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await ProblemResponse.ReadAsync(response, Token);
        problem.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
        problem.ErrorFields.Should().BeEquivalentTo("RepositoryId", "LaneName", "Prompt", "Mode");
    }

    [Fact]
    public async Task StartAgent_Should_Return404WithRepositoryNotFound_When_RepositoryIsUnknown()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await AgentApi.PostStartAsync(
            server.Client,
            new StartAgentRequest(AgentVendorContract.ClaudeCode, Guid.NewGuid(), "lane", "hello"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.RepositoryNotFound);
    }

    [Fact]
    public async Task StartAgent_Should_Return409WithLaneAlreadyExists_When_LaneNameIsUsed()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        await AgentApi.StartAsync(server.Client, registered.Id, "taken", "hello", Token);

        using var response = await AgentApi.PostStartAsync(
            server.Client,
            new StartAgentRequest(AgentVendorContract.ClaudeCode, registered.Id, "taken", "hello"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneAlreadyExists);
    }

    [Fact]
    public async Task StartAgent_Should_Return424AndMarkFailed_When_ClaudeExecutableIsMissing()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?> { ["ClaudeCodeOptions:ExecutablePath"] = "/nonexistent/claude" },
            Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await AgentApi.PostStartAsync(
            server.Client,
            new StartAgentRequest(AgentVendorContract.ClaudeCode, registered.Id, "missing", "hello"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.FailedDependency);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.AgentExecutableNotFound);
        var sessions = await server.Client.GetFromJsonAsync(
            ApiRoutes.Agents.Collection,
            LaneforgeJsonContext.Default.IReadOnlyListAgentSessionContract,
            Token);
        sessions.Should().ContainSingle().Which.Status.Should().Be(AgentSessionStatusContract.Failed);
    }

    [Fact]
    public async Task AgentEndpoints_Should_Return404WithAgentNotFound_When_AgentIsUnknown()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var agentId = Guid.NewGuid();

        using var message = await AgentApi.PostMessageAsync(server.Client, agentId, "hello", Token);
        using var stop = await server.Client.PostAsync(AgentApi.Route(ApiRoutes.Agents.Stop, agentId), null, Token);
        using var events = await server.Client.GetAsync(AgentApi.Route(ApiRoutes.Agents.Events, agentId), Token);

        foreach (var response in new[] { message, stop, events })
        {
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.AgentNotFound);
        }
    }

    [Fact]
    public async Task GetAgentEvents_Should_Return400_When_LimitIsOutOfRange()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await server.Client.GetAsync(
            $"{AgentApi.Route(ApiRoutes.Agents.Events, Guid.NewGuid())}?limit=0",
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorFields.Should().Equal("Limit");
    }

    [Fact]
    public async Task GetAgentEvents_Should_ReturnOnlyLaterEvents_When_AfterIsGiven()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "pager", "hello", Token);
        var all = await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);

        var later = await server.Client.GetFromJsonAsync(
            $"{AgentApi.Route(ApiRoutes.Agents.Events, session.Id)}?after=2&limit=2",
            LaneforgeJsonContext.Default.IReadOnlyListAgentEventContract,
            Token);

        later!.Select(agentEvent => agentEvent.Sequence).Should().Equal(3, 4);
        all.Count.Should().BeGreaterThan(4);
    }

    [Fact]
    public async Task GetAgent_Should_ReturnSessionOr404_When_IdIsKnownOrNot()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "single", "hello", Token);

        var found = await server.Client.GetFromJsonAsync(
            AgentApi.Route(ApiRoutes.Agents.ById, session.Id),
            LaneforgeJsonContext.Default.AgentSessionContract,
            Token);
        using var missing = await server.Client.GetAsync(AgentApi.Route(ApiRoutes.Agents.ById, Guid.NewGuid()), Token);

        found!.Id.Should().Be(session.Id);
        missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
