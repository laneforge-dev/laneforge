using System.Net.ServerSentEvents;
using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Core.Abstraction.Events;
using Laneforge.Core.Abstraction.Store;
using Laneforge.Core.PendingInputs.Models;
using Laneforge.Core.Store.Models;
using Laneforge.Host.Features.Agents.Events;
using Laneforge.Host.Features.Events.Services;
using Laneforge.Host.Features.PendingInputs.Events;
using Laneforge.Host.Features.PendingInputs.Services;
using Laneforge.Host.Features.Radar.Events;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Host.IntegrationTests.Tests.Events;

public sealed class EventHandlerTests : IAsyncLifetime
{
    private HostTestServer _server = null!;
    private ServerEventSubscription _subscription = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _server = await HostTestServer.StartAsync(cancellationToken: Token);
        _subscription = _server.GetRequiredService<ServerEventBroadcaster>().Subscribe();
    }

    public async ValueTask DisposeAsync()
    {
        _subscription.Dispose();
        await _server.DisposeAsync();
    }

    [Fact]
    public async Task AgentEventRecorded_Should_PublishAgentEvent()
    {
        var sessionId = Guid.NewGuid();
        var record = new AgentEventRecord(7, sessionId, 3, "text", """{"text":"hello"}""", DateTimeOffset.UtcNow);

        await DispatchAsync(new AgentEventRecorded(record));

        var published = JsonSerializer.Deserialize(Single(ServerEventTypes.AgentEvent).Data, LaneforgeJsonContext.Default.AgentEventContract)!;
        published.SessionId.Should().Be(sessionId);
        published.Sequence.Should().Be(3);
        published.Text.Should().Be("hello");
    }

    [Fact]
    public async Task AgentSessionChanged_Should_PublishAgentUpdatedWithLiveState()
    {
        var now = DateTimeOffset.UtcNow;
        var session = new AgentSession(
            Guid.NewGuid(),
            AgentSessionKind.Managed,
            AgentVendor.ClaudeCode,
            null,
            null,
            null,
            "/tmp/work",
            "Title",
            AgentSessionStatus.Running,
            null,
            null,
            now,
            now) { Revision = 4 };

        await DispatchAsync(new AgentSessionChanged(session));

        var published = JsonSerializer.Deserialize(Single(ServerEventTypes.AgentUpdated).Data, LaneforgeJsonContext.Default.AgentSessionContract)!;
        published.Id.Should().Be(session.Id);
        published.Revision.Should().Be(4);
        published.Status.Should().Be(AgentSessionStatusContract.Running);
        published.IsLive.Should().BeFalse();
    }

    [Fact]
    public async Task RadarUpdated_Should_PublishRadarSnapshot()
    {
        var snapshot = new RadarSnapshotContract(Guid.NewGuid(), "main", "abc", DateTimeOffset.UtcNow, [], [], null);

        await DispatchAsync(new RadarUpdated(snapshot));

        var published = JsonSerializer.Deserialize(Single(ServerEventTypes.RadarUpdated).Data, LaneforgeJsonContext.Default.RadarSnapshotContract)!;
        published.RepositoryId.Should().Be(snapshot.RepositoryId);
        published.BaseCommit.Should().Be("abc");
    }

    [Fact]
    public async Task PendingInputChanged_Should_PublishInput_When_ItIsStillOpen()
    {
        var input = RegisterOpenInput();

        await DispatchAsync(new PendingInputChanged(input));

        var published = JsonSerializer.Deserialize(Single(ServerEventTypes.PendingInputUpdated).Data, LaneforgeJsonContext.Default.PendingInputContract)!;
        published.Id.Should().Be(input.Id);
        published.Status.Should().Be(PendingInputStatusContract.Open);
    }

    [Fact]
    public async Task PendingInputChanged_Should_SkipOpenInput_When_ItWasResolvedMeanwhile()
    {
        var input = RegisterOpenInput();
        _server.GetRequiredService<PendingInputStore>().Resolve(input.Id, PendingInputStatus.Cancelled);

        await DispatchAsync(new PendingInputChanged(input));
        await DispatchAsync(new PendingInputChanged(input with { Status = PendingInputStatusContract.Cancelled }));

        var published = JsonSerializer.Deserialize(Single(ServerEventTypes.PendingInputUpdated).Data, LaneforgeJsonContext.Default.PendingInputContract)!;
        published.Status.Should().Be(PendingInputStatusContract.Cancelled);
    }

    private PendingInputContract RegisterOpenInput() =>
        _server.GetRequiredService<PendingInputStore>().Register(
            Guid.NewGuid(),
            PendingInputSource.Hook,
            new PendingInputRequest("request", PendingInputKind.Approval, "Allow Bash?"));

    private Task DispatchAsync<TEvent>(TEvent @event)
        where TEvent : IEvent =>
        _server.InScopeAsync(async services =>
        {
            services.GetRequiredService<IEventCollection>().AddEvent(@event);
            await services.GetRequiredService<ILaneforgeDatabase>().SaveChangesAsync(Token);
        });

    private SseItem<string> Single(string eventType)
    {
        List<SseItem<string>> items = [];
        while (_subscription.TryRead(out var item))
        {
            if (item.EventType == eventType)
            {
                items.Add(item);
            }
        }

        return items.Should().ContainSingle().Subject;
    }
}
