namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class AgentSessionStatusTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(AgentVendorContract.ClaudeCode)]
    [InlineData(AgentVendorContract.Codex)]
    public async Task Revision_Should_IncreaseStrictlyAndReachIdle_When_TurnsAndArchiveChangeSession(AgentVendorContract vendor)
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var started = await AgentApi.StartAsync(server.Client, registered.Id, "revisions", "hello", Token, vendor);

        await AgentApi.WaitForEventsAsync(server.Client, started.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var firstIdle = await AgentApi.GetSessionAsync(server.Client, started.Id, Token);
        using var sent = await AgentApi.PostMessageAsync(server.Client, started.Id, "again", Token);
        await AgentApi.WaitForEventsAsync(server.Client, started.Id, list => AgentApi.IdleCount(list) == 2, Token);
        var secondIdle = await AgentApi.GetSessionAsync(server.Client, started.Id, Token);
        await AgentApi.StopAsync(server.Client, started.Id, Token);
        var stopped = await AgentApi.GetSessionAsync(server.Client, started.Id, Token);
        using var archiveResponse = await server.Client.PostAsync(AgentApi.Route(ApiRoutes.Agents.Archive, started.Id), null, Token);
        var archived = (await archiveResponse.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;
        var listed = await AgentApi.GetSessionAsync(server.Client, started.Id, Token);

        firstIdle.Status.Should().Be(AgentSessionStatusContract.Idle);
        secondIdle.Status.Should().Be(AgentSessionStatusContract.Idle);
        started.Revision.Should().BeLessThanOrEqualTo(firstIdle.Revision);
        new[] { firstIdle.Revision, secondIdle.Revision, stopped.Revision, archived.Revision }
            .Should().BeInAscendingOrder().And.OnlyHaveUniqueItems();
        archived.Revision.Should().Be(stopped.Revision + 1);
        listed.Revision.Should().Be(archived.Revision);
    }

    [Fact]
    public async Task SendAgentMessage_Should_KeepRunningUntilLastResult_When_ClaudeTurnIsQueued()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "queued", "QUEUED", Token);

        await AgentApi.WaitForEventsAsync(
            server.Client,
            session.Id,
            list => list.Count(agentEvent => agentEvent.Kind == AgentEventKindContract.Usage) == 1,
            Token);
        var midTurn = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);
        var midEvents = await AgentApi.GetEventsAsync(server.Client, session.Id, Token);
        using var second = await AgentApi.PostMessageAsync(server.Client, session.Id, "second", Token);
        var events = await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var final = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);

        midTurn.Status.Should().Be(AgentSessionStatusContract.Running);
        AgentApi.IdleCount(midEvents).Should().Be(0);
        second.StatusCode.Should().Be(HttpStatusCode.Accepted);
        events.Count(agentEvent => agentEvent.Kind == AgentEventKindContract.Usage).Should().Be(2);
        events.Where(agentEvent => agentEvent.Kind == AgentEventKindContract.Status).Last().Status.Should().Be(AgentSessionStatusContract.Idle);
        final.Status.Should().Be(AgentSessionStatusContract.Idle);
        final.Revision.Should().BeGreaterThan(midTurn.Revision);
    }
}
