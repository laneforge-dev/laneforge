using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Contracts.Features.Agents.Endpoints.StartAgent;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class SendFailureTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SendAgentMessage_Should_RestoreIdleAndRecordError_When_LiveRunRejectsTheMessage()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "send-fails", "hello", Token, AgentVendorContract.Codex);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var before = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);

        using var response = await AgentApi.PostMessageAsync(server.Client, session.Id, "FAILSEND", Token);
        var events = await AgentApi.GetEventsAsync(server.Client, session.Id, Token);
        var after = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.AgentSendFailed);
        after.Status.Should().Be(AgentSessionStatusContract.Idle);
        after.IsLive.Should().BeTrue();
        after.Revision.Should().BeGreaterThan(before.Revision);
        events.Should().ContainSingle(agentEvent => agentEvent.Kind == AgentEventKindContract.Error)
            .Which.Should().Match<AgentEventContract>(agentEvent => agentEvent.IsError && agentEvent.Text!.Contains("turn rejected"));
    }

    [Fact]
    public async Task SendAgentMessage_Should_AcceptNextMessage_When_PreviousSendFailed()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "send-recovers", "hello", Token, AgentVendorContract.Codex);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        using var failed = await AgentApi.PostMessageAsync(server.Client, session.Id, "FAILSEND", Token);

        using var response = await AgentApi.PostMessageAsync(server.Client, session.Id, "again", Token);
        var events = await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 2, Token);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        events.Should().Contain(agentEvent => agentEvent.Kind == AgentEventKindContract.Text && agentEvent.Text == "echo: again");
    }

    [Fact]
    public async Task StartAgent_Should_MarkSessionFailedAndRecordError_When_FirstSendFails()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await AgentApi.PostStartAsync(
            server.Client,
            new StartAgentRequest(AgentVendorContract.Codex, registered.Id, "first-send-fails", "FAILSEND"),
            Token);
        var session = (await AgentApi.ListSessionsAsync(server.Client, Token)).Single();
        var events = await AgentApi.GetEventsAsync(server.Client, session.Id, Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.AgentSendFailed);
        session.Status.Should().Be(AgentSessionStatusContract.Failed);
        session.IsLive.Should().BeFalse();
        events.Should().ContainSingle(agentEvent => agentEvent.Kind == AgentEventKindContract.Error)
            .Which.Text.Should().Contain("turn rejected");
    }

    [Fact]
    public async Task SendAgentMessage_Should_KeepResponseUnreadOnlyUntilSendSucceeds_When_FirstSendFails()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "unread-response", "hello", Token, AgentVendorContract.Codex);
        var unread = await AgentApi.WaitForResponseStateAsync(server.Client, session.Id, AgentApi.IsUnread, Token);

        using var failed = await AgentApi.PostMessageAsync(server.Client, session.Id, "FAILSEND", Token);
        var afterFailure = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);
        using var succeeded = await AgentApi.PostMessageAsync(server.Client, session.Id, "again", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 2, Token);
        var afterSuccess = await AgentApi.WaitForResponseStateAsync(
            server.Client,
            session.Id,
            current => current.LastResponseSequence > unread.LastResponseSequence,
            Token);

        AgentApi.IsUnread(afterFailure).Should().BeTrue();
        afterFailure.LastResponseSequence.Should().Be(unread.LastResponseSequence);
        afterSuccess.ReviewedSequence.Should().Be(unread.LastResponseSequence);
        AgentApi.IsUnread(afterSuccess).Should().BeTrue();
    }
}