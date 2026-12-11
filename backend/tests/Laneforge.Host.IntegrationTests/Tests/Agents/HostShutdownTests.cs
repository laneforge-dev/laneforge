using Laneforge.Core.Abstraction.Events;
using Laneforge.Host.Features.Agents.Events;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class HostShutdownTests
{
    private static readonly TimeSpan Hold = TimeSpan.FromSeconds(2);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Dispose_Should_ReleaseDatabase_When_ShutdownTimesOutDuringAgentWork()
    {
        using var repository = GitTestRepository.Create();
        var handler = new HoldingAgentTextHandler(Hold);
        var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?> { ["ObservedSessionsOptions:Enabled"] = "false" },
            Token,
            services => services.AddSingleton<IEventHandler<AgentEventRecorded>>(handler));
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        await AgentApi.StartAsync(server.Client, registered.Id, $"lane-{Guid.NewGuid():N}"[..12], "SLOW", Token);
        await handler.Entered.WaitAsync(Token);

        var dispose = async () => await server.StopAndDisposeAsync(new CancellationToken(canceled: true));

        await dispose.Should().NotThrowAsync();
    }
}
