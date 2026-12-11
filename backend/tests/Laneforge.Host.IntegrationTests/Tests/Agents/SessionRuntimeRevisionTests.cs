using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class SessionRuntimeRevisionTests
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(15);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StopAgent_Should_PublishFinalUpdateWithHigherRevisionAndNotLive_When_RunIsUnregistered()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        using var stream = await server.Client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);
        using var reader = new ServerSentEventReader(await stream.Content.ReadAsStreamAsync(Token));
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.Ready, WaitTimeout, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "stopper", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);

        var stopped = await AgentApi.StopAsync(server.Client, session.Id, Token);
        var updates = await ReadUpdatesUntilAsync(reader, session.Id, update => update is { Status: AgentSessionStatusContract.Stopped, IsLive: false });

        var stoppedWhileLive = updates.Single(update => update is { Status: AgentSessionStatusContract.Stopped, IsLive: true });
        var final = updates[^1];
        final.Revision.Should().BeGreaterThan(stoppedWhileLive.Revision);
        stopped.IsLive.Should().BeFalse();
        stopped.Revision.Should().Be(final.Revision);
        updates.Select(update => update.Revision).Should().BeInAscendingOrder().And.OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task StartAgent_Should_PublishLiveUpdateWithHigherRevision_When_RunIsRegistered()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        using var stream = await server.Client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);
        using var reader = new ServerSentEventReader(await stream.Content.ReadAsStreamAsync(Token));
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.Ready, WaitTimeout, Token);

        var session = await AgentApi.StartAsync(server.Client, registered.Id, "registered", "hello", Token);
        var updates = await ReadUpdatesUntilAsync(reader, session.Id, update => update is { Status: AgentSessionStatusContract.Idle, IsLive: true });

        updates.Should().Contain(update => update.IsLive);
        updates.Select(update => update.Revision).Should().BeInAscendingOrder().And.OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task StartAgent_Should_PublishIdleEventBeforeIdleUpdate_When_TurnEnds()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        using var stream = await server.Client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);
        using var reader = new ServerSentEventReader(await stream.Content.ReadAsStreamAsync(Token));
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.Ready, WaitTimeout, Token);

        var session = await AgentApi.StartAsync(server.Client, registered.Id, "ordered", "hello", Token);
        var idleEventSeen = false;
        var idleEventPrecededUpdate = false;
        await reader.ReadUntilAsync(
            serverEvent =>
            {
                if (serverEvent.Type == ServerEventTypes.AgentEvent)
                {
                    var agentEvent = JsonSerializer.Deserialize(serverEvent.Data, LaneforgeJsonContext.Default.AgentEventContract)!;
                    idleEventSeen |= agentEvent.SessionId == session.Id && agentEvent.Status == AgentSessionStatusContract.Idle;
                    return false;
                }

                if (serverEvent.Type != ServerEventTypes.AgentUpdated)
                {
                    return false;
                }

                var update = JsonSerializer.Deserialize(serverEvent.Data, LaneforgeJsonContext.Default.AgentSessionContract)!;
                if (update.Id != session.Id || update.Status != AgentSessionStatusContract.Idle)
                {
                    return false;
                }

                idleEventPrecededUpdate = idleEventSeen;
                return true;
            },
            WaitTimeout,
            Token);

        idleEventPrecededUpdate.Should().BeTrue();
    }

    [Fact]
    public async Task StartAgent_Should_PublishNotLiveUpdateWithHigherRevision_When_ProcessExits()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        using var stream = await server.Client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);
        using var reader = new ServerSentEventReader(await stream.Content.ReadAsStreamAsync(Token));
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.Ready, WaitTimeout, Token);

        var session = await AgentApi.StartAsync(server.Client, registered.Id, "crasher", "CRASH", Token);
        var updates = await ReadUpdatesUntilAsync(reader, session.Id, update => update is { IsLive: false, Status: AgentSessionStatusContract.Stopped or AgentSessionStatusContract.Failed });
        var stored = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);

        var live = updates.Where(update => update.IsLive).ToList();
        live.Should().NotBeEmpty();
        updates[^1].Revision.Should().BeGreaterThan(live.Max(update => update.Revision));
        stored.IsLive.Should().BeFalse();
        stored.Revision.Should().Be(updates[^1].Revision);
    }

    [Fact]
    public async Task RemoveRepository_Should_BumpAndPublishObservedSession_When_RepositoryIdIsCleared()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("terminal", "feature/terminal");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        await HostApi.SetDiscoveryAsync(server.Client, true, Token);
        var sessionId = Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, lanePath, sessionId),
            ObservedLogs.ClaudeUser(sessionId, lanePath, "Observed work"),
            Token);
        var observed = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);
        using var stream = await server.Client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);
        using var reader = new ServerSentEventReader(await stream.Content.ReadAsStreamAsync(Token));
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.Ready, WaitTimeout, Token);
        var before = await AgentApi.GetSessionAsync(server.Client, observed.Id, Token);

        using var removed = await server.Client.DeleteAsync(HostApi.Route(ApiRoutes.Repositories.ById, registered.Id), Token);
        var updates = await ReadUpdatesUntilAsync(reader, observed.Id, update => update.RepositoryId is null);
        var stored = await AgentApi.GetSessionAsync(server.Client, observed.Id, Token);

        before.RepositoryId.Should().Be(registered.Id);
        removed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        updates[^1].Revision.Should().BeGreaterThan(before.Revision);
        stored.RepositoryId.Should().BeNull();
        stored.Revision.Should().Be(updates[^1].Revision);
    }

    [Fact]
    public async Task ArchiveAgent_Should_PublishSameRevisionAsResponse_When_SessionIsArchived()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "archivist", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        await AgentApi.StopAsync(server.Client, session.Id, Token);
        using var stream = await server.Client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);
        using var reader = new ServerSentEventReader(await stream.Content.ReadAsStreamAsync(Token));
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.Ready, WaitTimeout, Token);

        using var response = await server.Client.PostAsync(AgentApi.Route(ApiRoutes.Agents.Archive, session.Id), null, Token);
        var archived = (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;
        var updates = await ReadUpdatesUntilAsync(reader, session.Id, update => update.ArchivedAt is not null);

        updates[^1].Revision.Should().Be(archived.Revision);
    }

    private static async Task<List<AgentSessionContract>> ReadUpdatesUntilAsync(
        ServerSentEventReader reader,
        Guid sessionId,
        Func<AgentSessionContract, bool> stop)
    {
        List<AgentSessionContract> updates = [];
        await reader.ReadUntilAsync(
            serverEvent =>
            {
                if (serverEvent.Type != ServerEventTypes.AgentUpdated)
                {
                    return false;
                }

                var update = JsonSerializer.Deserialize(serverEvent.Data, LaneforgeJsonContext.Default.AgentSessionContract)!;
                if (update.Id != sessionId)
                {
                    return false;
                }

                updates.Add(update);
                return stop(update);
            },
            WaitTimeout,
            Token);
        return updates;
    }
}
