using System.Text.Json;
using Laneforge.Core.Store.Models;
using Laneforge.Core.Store.Options;
using Laneforge.Core.Store.Queries;
using Laneforge.Core.Store.Sqlite;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.Events.Services;
using Laneforge.Host.Features.LiveSessions.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class AgentSessionWriterTests : IDisposable
{
    private readonly string _rootPath = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly LaneforgeDatabase _database;
    private readonly ServerEventSubscription _subscription;
    private readonly AgentSessionWriter _writer;

    public AgentSessionWriterTests()
    {
        _database = new LaneforgeDatabase(new LaneforgeDatabaseOptions(
            Options.Create(new StoreOptions { DatabasePath = Path.Combine(_rootPath, "laneforge.db") })));
        var broadcaster = new ServerEventBroadcaster();
        _subscription = broadcaster.Subscribe();
        _writer = new AgentSessionWriter(
            _database,
            new AgentEventPublisher(broadcaster, new LiveSessionRegistry(TimeProvider.System)),
            NullLogger<AgentSessionWriter>.Instance);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _subscription.Dispose();
        _database.Dispose();
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, recursive: true);
        }
    }

    [Fact]
    public async Task AddAsync_Should_StoreRevisionZeroAndPublish_When_SessionIsNew()
    {
        var added = await _writer.AddAsync(NewSession() with { Revision = 5 }, Token);

        added.Revision.Should().Be(0);
        (await _database.AgentSessions.FindAsync(added.Id, Token))!.Revision.Should().Be(0);
        Published().Select(session => session.Revision).Should().Equal(0);
    }

    [Fact]
    public async Task UpdateAsync_Should_NotWriteBumpOrPublish_When_ChangeLeavesSessionUnchanged()
    {
        var added = await _writer.AddAsync(NewSession(), Token);
        Published();

        var result = await _writer.UpdateAsync(added.Id, session => session with { Revision = 99 }, Token);

        result.Should().Be(added);
        (await _database.AgentSessions.FindAsync(added.Id, Token))!.Revision.Should().Be(0);
        Published().Should().BeEmpty();
    }

    [Fact]
    public async Task UpdateAsync_Should_IncrementRevisionAndPublishStoredRevision_When_ChangeAltersSession()
    {
        var added = await _writer.AddAsync(NewSession(), Token);
        Published();

        var result = await _writer.UpdateAsync(added.Id, session => session with { Title = "Renamed" }, Token);

        var stored = await _database.AgentSessions.FindAsync(added.Id, Token);
        result.Should().Be(stored);
        stored!.Revision.Should().Be(1);
        stored.Title.Should().Be("Renamed");
        Published().Select(session => session.Revision).Should().Equal(stored.Revision);
    }

    [Fact]
    public async Task UpdateAsync_Should_ReturnNull_When_SessionDoesNotExist()
    {
        var result = await _writer.UpdateAsync(Guid.NewGuid(), session => session with { Title = "x" }, Token);

        result.Should().BeNull();
        Published().Should().BeEmpty();
    }

    [Fact]
    public async Task TouchAsync_Should_IncrementRevisionAndPublish_When_SessionExists()
    {
        var added = await _writer.AddAsync(NewSession(), Token);
        Published();

        var first = await _writer.TouchAsync(added.Id, Token);
        var second = await _writer.TouchAsync(added.Id, Token);

        first!.Revision.Should().Be(1);
        second!.Revision.Should().Be(2);
        Published().Select(session => session.Revision).Should().Equal(1, 2);
    }

    [Fact]
    public async Task TouchAsync_Should_ReturnNull_When_SessionDoesNotExist()
    {
        (await _writer.TouchAsync(Guid.NewGuid(), Token)).Should().BeNull();
        Published().Should().BeEmpty();
    }

    [Fact]
    public async Task RemoveAsync_Should_DeleteSession_When_SessionExists()
    {
        var added = await _writer.AddAsync(NewSession(), Token);

        await _writer.RemoveAsync(added.Id, Token);

        (await _database.AgentSessions.FindAsync(added.Id, Token)).Should().BeNull();
    }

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

    private List<AgentSessionContract> Published()
    {
        List<AgentSessionContract> sessions = [];
        while (_subscription.TryRead(out var item))
        {
            sessions.Add(JsonSerializer.Deserialize(item.Data, LaneforgeJsonContext.Default.AgentSessionContract)!);
        }

        return sessions;
    }
}
