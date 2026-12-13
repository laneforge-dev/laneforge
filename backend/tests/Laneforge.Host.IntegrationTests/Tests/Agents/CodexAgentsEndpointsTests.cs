using Laneforge.Contracts.Features.Agents.Endpoints.StartAgent;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class CodexAgentsEndpointsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StartAgent_Should_RunCodexTurnInNewLane_When_VendorIsCodex()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var session = await AgentApi.StartAsync(server.Client, registered.Id, "codex-lane", "WRITE:codex.txt", Token, AgentVendorContract.Codex);
        var events = await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);

        session.Vendor.Should().Be(AgentVendorContract.Codex);
        session.ExternalSessionId.Should().StartWith("fake-thread-");
        repository.Git(session.Cwd, "rev-parse", "--abbrev-ref", "HEAD").Trim().Should().Be("lf/codex-lane");
        events.Should().ContainSingle(agentEvent => agentEvent.Kind == AgentEventKindContract.FileChange)
            .Which.FilePath.Should().Be(Path.Combine(session.Cwd, "codex.txt"));
        var usage = events.Should().ContainSingle(agentEvent => agentEvent.Kind == AgentEventKindContract.Usage).Subject;
        usage.InputTokens.Should().Be(100);
        usage.OutputTokens.Should().Be(20);
        usage.Usage!.Model.Should().Be("gpt-5-codex");
        usage.CostSource.Should().Be(CostSourceContract.Estimated);
        usage.CostUsd.Should().BeApproximately(100 * 1.25e-6 + 20 * 10e-6, 1e-12);
        var stored = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);
        stored.ExternalSessionId.Should().StartWith("fake-thread-");
        stored.TotalCostUsd.Should().BeApproximately(usage.CostUsd!.Value, 1e-12);
        stored.CostEstimated.Should().BeTrue();
        stored.Status.Should().Be(AgentSessionStatusContract.Idle);
    }

    [Fact]
    public async Task SendAgentMessage_Should_ResumeCodexThread_When_ProcessWasStopped()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "codex-resume", "hello", Token, AgentVendorContract.Codex);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var stopped = await AgentApi.StopAsync(server.Client, session.Id, Token);

        using var response = await AgentApi.PostMessageAsync(server.Client, session.Id, "again", Token);
        var events = await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 2, Token);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        stopped.Status.Should().Be(AgentSessionStatusContract.Stopped);
        events.Should().Contain(agentEvent => agentEvent.Kind == AgentEventKindContract.Text && agentEvent.Text == "echo: again");
        (await AgentApi.GetSessionAsync(server.Client, session.Id, Token)).ExternalSessionId.Should().Be(stopped.ExternalSessionId);
    }

    [Fact]
    public async Task InterruptAgent_Should_Succeed_When_CodexReportsNoActiveTurn()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "codex-no-active", "NOACTIVE", Token, AgentVendorContract.Codex);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => list.Any(e => e.Text == "working"), Token);

        var interrupted = await AgentApi.InterruptAsync(server.Client, session.Id, Token);
        var events = await AgentApi.GetEventsAsync(server.Client, session.Id, Token);

        interrupted.IsLive.Should().BeTrue();
        events.Should().NotContain(e => e.IsError);
    }

    [Fact]
    public async Task StartAgent_Should_Return502WithStartFailed_When_CodexAppServerDoesNotAnswer()
    {
        using var repository = GitTestRepository.Create();
        var timeProvider = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?>
            {
                ["CodexOptions:ExecutablePath"] = FakeAgentExecutables.Claude,
                ["CodexOptions:RequestTimeout"] = "00:00:30"
            },
            Token,
            HostTestServer.WithTimeProvider(timeProvider));
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await timeProvider.AdvanceUntilCompletedAsync(
            AgentApi.PostStartAsync(
                server.Client,
                new StartAgentRequest(AgentVendorContract.Codex, registered.Id, "codex-broken", "hello"),
                Token),
            TimeSpan.FromSeconds(30),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.AgentStartFailed);
    }
}
