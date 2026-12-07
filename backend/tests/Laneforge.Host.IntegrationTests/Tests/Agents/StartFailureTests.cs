using Laneforge.Contracts.Features.Agents.Endpoints.StartAgent;
using Laneforge.Core.Abstraction.Agents;
using Laneforge.Core.Store.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class StartFailureTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StartAgent_Should_MarkSessionFailedAndRecordError_When_StartThrowsAnyException()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await StartServerAsync(new IOException("disk gone"));
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await AgentApi.PostStartAsync(
            server.Client,
            new StartAgentRequest(AgentVendorContract.Codex, registered.Id, "start-throws", "hello"),
            Token);
        var session = (await AgentApi.ListSessionsAsync(server.Client, Token)).Single();
        var events = await AgentApi.GetEventsAsync(server.Client, session.Id, Token);

        response.IsSuccessStatusCode.Should().BeFalse();
        session.Status.Should().Be(AgentSessionStatusContract.Failed);
        events.Should().ContainSingle(agentEvent => agentEvent.Kind == AgentEventKindContract.Error)
            .Which.Text.Should().Contain("disk gone");
    }

    [Fact]
    public async Task StartAgent_Should_MarkSessionStoppedWithoutError_When_StartIsCancelled()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await StartServerAsync(new OperationCanceledException());
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await AgentApi.PostStartAsync(
            server.Client,
            new StartAgentRequest(AgentVendorContract.Codex, registered.Id, "start-cancelled", "hello"),
            Token);
        var session = (await AgentApi.ListSessionsAsync(server.Client, Token)).Single();
        var events = await AgentApi.GetEventsAsync(server.Client, session.Id, Token);

        response.IsSuccessStatusCode.Should().BeFalse();
        session.Status.Should().Be(AgentSessionStatusContract.Stopped);
        events.Should().NotContain(agentEvent => agentEvent.Kind == AgentEventKindContract.Error);
    }

    private static Task<HostTestServer> StartServerAsync(Exception exception) =>
        HostTestServer.StartAsync(
            cancellationToken: Token,
            configureServices: services =>
            {
                services.RemoveAll<IAgentVendor>();
                services.AddSingleton<IAgentVendor>(new ThrowingAgentVendor(AgentVendor.Codex, exception));
                services.AddSingleton<IAgentVendor>(new ThrowingAgentVendor(AgentVendor.ClaudeCode, exception));
            });
}
