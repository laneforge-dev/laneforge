using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Core.Abstraction.Events;
using Laneforge.Core.Abstraction.Store;
using Laneforge.Core.Store.Models;
using Laneforge.Core.Store.Queries;
using Laneforge.Host.Features.Agents.Events;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.Events.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class AgentSessionWriterTests : IAsyncLifetime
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
    public async Task AddAsync_Should_StoreRevisionZeroAndPublish_When_SessionIsNew()
    {
        var added = await AddAsync(NewSession() with { Revision = 5 });

        added.Revision.Should().Be(0);
        (await FindAsync(added.Id))!.Revision.Should().Be(0);
        Published().Select(session => session.Revision).Should().Equal(0);
    }

    [Fact]
    public async Task UpdateAsync_Should_NotWriteBumpOrPublish_When_ChangeLeavesSessionUnchanged()
    {
        var added = await AddAsync(NewSession());
        Published();

        var result = await UpdateAsync(added.Id, session => session with { Revision = 99 });

        result.Should().Be(added);
        (await FindAsync(added.Id))!.Revision.Should().Be(0);
        Published().Should().BeEmpty();
    }

    [Fact]
    public async Task UpdateAsync_Should_IncrementRevisionAndPublishStoredRevision_When_ChangeAltersSession()
    {
        var added = await AddAsync(NewSession());
        Published();

        var result = await UpdateAsync(added.Id, session => session with { Title = "Renamed" });

        var stored = await FindAsync(added.Id);
        result.Should().Be(stored);
        stored!.Revision.Should().Be(1);
        stored.Title.Should().Be("Renamed");
        Published().Select(session => session.Revision).Should().Equal(stored.Revision);
    }

    [Fact]
    public async Task UpdateAsync_Should_StoreAndBumpWithoutPublishing_When_OnlyUpdatedAtChanges()
    {
        var added = await AddAsync(NewSession());
        Published();

        var result = await UpdateAsync(added.Id, session => session with { UpdatedAt = session.UpdatedAt.AddMinutes(1) });

        var stored = await FindAsync(added.Id);
        result.Should().Be(stored);
        stored!.Revision.Should().Be(1);
        stored.UpdatedAt.Should().Be(added.UpdatedAt.AddMinutes(1));
        Published().Should().BeEmpty();
    }

    [Fact]
    public async Task UpdateAsync_Should_PublishStoredRevision_When_StatusChangesAlongsideUpdatedAt()
    {
        var added = await AddAsync(NewSession());
        await UpdateAsync(added.Id, session => session with { UpdatedAt = session.UpdatedAt.AddMinutes(1) });
        Published();

        var result = await UpdateAsync(
            added.Id,
            session => session with { Status = AgentSessionStatus.Running, UpdatedAt = session.UpdatedAt.AddMinutes(1) });

        result!.Revision.Should().Be(2);
        Published().Select(session => (session.Revision, session.Status)).Should().Equal((2, AgentSessionStatusContract.Running));
    }

    [Fact]
    public async Task UpdateAsync_Should_PublishEventBeforeSession_When_TheUnitOfWorkRecordsAnEvent()
    {
        var added = await AddAsync(NewSession());
        Published();

        await _server.InScopeAsync(services =>
        {
            var database = services.GetRequiredService<ILaneforgeDatabase>();
            var events = services.GetRequiredService<IEventCollection>();
            return services.GetRequiredService<AgentSessionWriter>().UpdateAsync(
                added.Id,
                session =>
                {
                    var record = new AgentEventRecord(0, session.Id, 0, "text", "{}", DateTimeOffset.UtcNow);
                    database.AgentEvents.Add(record);
                    events.AddEvent(new AgentEventRecorded(record));
                    return session with { Status = AgentSessionStatus.Running };
                },
                Token);
        });

        PublishedTypes().Should().Equal(ServerEventTypes.AgentEvent, ServerEventTypes.AgentUpdated);
    }

    [Fact]
    public async Task UpdateAsync_Should_ReturnNull_When_SessionDoesNotExist()
    {
        var result = await UpdateAsync(Guid.NewGuid(), session => session with { Title = "x" });

        result.Should().BeNull();
        Published().Should().BeEmpty();
    }

    [Fact]
    public async Task TouchAsync_Should_IncrementRevisionAndPublish_When_SessionExists()
    {
        var added = await AddAsync(NewSession());
        Published();

        var first = await TouchAsync(added.Id);
        var second = await TouchAsync(added.Id);

        first!.Revision.Should().Be(1);
        second!.Revision.Should().Be(2);
        Published().Select(session => session.Revision).Should().Equal(1, 2);
    }

    [Fact]
    public async Task TouchAsync_Should_ReturnNull_When_SessionDoesNotExist()
    {
        (await TouchAsync(Guid.NewGuid())).Should().BeNull();
        Published().Should().BeEmpty();
    }

    [Fact]
    public async Task RemoveAsync_Should_DeleteSession_When_SessionExists()
    {
        var added = await AddAsync(NewSession());

        await _server.InScopeAsync(services => services.GetRequiredService<AgentSessionWriter>().RemoveAsync(added.Id, Token));

        (await FindAsync(added.Id)).Should().BeNull();
    }

    private Task<AgentSession> AddAsync(AgentSession session) =>
        _server.InScopeAsync(services => services.GetRequiredService<AgentSessionWriter>().AddAsync(session, Token));

    private Task<AgentSession?> UpdateAsync(Guid sessionId, Func<AgentSession, AgentSession> change) =>
        _server.InScopeAsync(services => services.GetRequiredService<AgentSessionWriter>().UpdateAsync(sessionId, change, Token));

    private Task<AgentSession?> TouchAsync(Guid sessionId) =>
        _server.InScopeAsync(services => services.GetRequiredService<AgentSessionWriter>().TouchAsync(sessionId, Token));

    private Task<AgentSession?> FindAsync(Guid sessionId) =>
        _server.InScopeAsync(services => services.GetRequiredService<ILaneforgeDatabase>().AgentSessions.FindAsync(sessionId, Token));

    private static AgentSession NewSession()
    {
        var now = DateTimeOffset.UtcNow;
        return new AgentSession(
            Guid.NewGuid(),
            AgentSessionKind.Managed,
            AgentVendor.ClaudeCode,
            null,
            null,
            null,
            "/tmp/work",
            null,
            AgentSessionStatus.Idle,
            null,
            null,
            now,
            now);
    }

    private List<string> PublishedTypes()
    {
        List<string> types = [];
        while (_subscription.TryRead(out var item))
        {
            if (item.EventType is ServerEventTypes.AgentEvent or ServerEventTypes.AgentUpdated)
            {
                types.Add(item.EventType);
            }
        }

        return types;
    }

    private List<AgentSessionContract> Published()
    {
        List<AgentSessionContract> sessions = [];
        while (_subscription.TryRead(out var item))
        {
            if (item.EventType == ServerEventTypes.AgentUpdated)
            {
                sessions.Add(JsonSerializer.Deserialize(item.Data, LaneforgeJsonContext.Default.AgentSessionContract)!);
            }
        }

        return sessions;
    }
}
