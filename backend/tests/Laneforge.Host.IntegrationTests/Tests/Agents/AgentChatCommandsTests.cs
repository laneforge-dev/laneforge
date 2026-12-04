namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class AgentChatCommandsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ClearAgent_Should_StartFreshVendorSessionWithDivider_When_NextMessageIsSent()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "clearer", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var before = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);

        var cleared = await AgentApi.ClearAsync(server.Client, session.Id, Token);
        using var response = await AgentApi.PostMessageAsync(server.Client, session.Id, "again", Token);
        var events = await AgentApi.WaitForEventsAsync(
            server.Client,
            session.Id,
            list => list.Any(agentEvent => agentEvent.Text == "echo: again") && AgentApi.IdleCount(list) == 3,
            Token);

        cleared.ExternalSessionId.Should().BeNull();
        cleared.Status.Should().Be(AgentSessionStatusContract.Idle);
        cleared.IsLive.Should().BeFalse();
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        events.Should().NotContain(agentEvent => agentEvent.Status == AgentSessionStatusContract.Stopped);
        events.Select(agentEvent => agentEvent.Kind).Should().ContainInOrder(
            AgentEventKindContract.Usage,
            AgentEventKindContract.Cleared,
            AgentEventKindContract.Prompt);
        var after = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);
        after.ExternalSessionId.Should().StartWith("fake-session-").And.NotBe(before.ExternalSessionId);
        after.LaneId.Should().Be(session.LaneId);
        after.IsLive.Should().BeTrue();
    }

    [Fact]
    public async Task ChangeAgentMode_Should_RestartWithNewModeAndResumeSession_When_AgentIsIdle()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "moder", "MODE", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var before = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);

        using var changed = await AgentApi.PostModeAsync(server.Client, session.Id, "plan", Token);
        var changedSession = await changed.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token);
        using var sent = await AgentApi.PostMessageAsync(server.Client, session.Id, "MODE", Token);
        var events = await AgentApi.WaitForEventsAsync(
            server.Client,
            session.Id,
            list => list.Any(agentEvent => agentEvent.Text == "echo: MODE plan"),
            Token);

        changed.StatusCode.Should().Be(HttpStatusCode.OK);
        changedSession!.Mode.Should().Be("plan");
        events.Should().Contain(agentEvent => agentEvent.Text == "echo: MODE acceptEdits");
        events.Should().ContainSingle(agentEvent => agentEvent.Kind == AgentEventKindContract.ModeChanged)
            .Which.Text.Should().Be("plan");
        events.Should().NotContain(agentEvent => agentEvent.Status == AgentSessionStatusContract.Stopped);
        var after = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);
        after.Mode.Should().Be("plan");
        after.ExternalSessionId.Should().Be(before.ExternalSessionId);
    }

    [Fact]
    public async Task ChangeAgentMode_Should_Return400_When_ModeIsUnknown()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await AgentApi.PostModeAsync(server.Client, Guid.NewGuid(), "yolo", Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorFields.Should().Equal("Mode");
    }

    [Fact]
    public async Task ClearAgent_Should_Return404_When_AgentIsUnknown()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await server.Client.PostAsync(AgentApi.Route(ApiRoutes.Agents.Clear, Guid.NewGuid()), null, Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.AgentNotFound);
    }
}
