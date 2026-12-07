using Laneforge.Core.Store.Exceptions;

namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class SaveChangesTests : StoreTestingBase
{
    [Fact]
    public async Task SaveChangesAsync_Should_PersistSessionEventsAndCursorTogether()
    {
        var session = StoreFactory.NewSession(externalSessionId: "external");
        var record = new AgentEventRecord(0, session.Id, 0, "text", "{\"text\":\"hello\"}", StoreFactory.At(1));
        var cursor = new ObservedLogCursor("/tmp/log.jsonl", session.Id, 12, 12, StoreFactory.At(1));

        await SaveAsync(database =>
        {
            database.AgentSessions.Add(session);
            database.AgentEvents.Add(record);
            database.ObservedLogCursors.Add(cursor);
        });

        record.Sequence.Should().Be(1);
        record.Id.Should().BePositive();
        using var verify = CreateDatabase();
        (await verify.AgentSessions.FindAsync(session.Id, CurrentCancellationToken)).Should().Be(session);
        (await verify.AgentEvents.ForSession(session.Id, 0, 10).ToListAsync(CurrentCancellationToken)).Should().Equal(record);
        (await verify.ObservedLogCursors.FindAsync(cursor.Path, CurrentCancellationToken)).Should().Be(cursor);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_PersistChildrenAddedBeforeTheirSession_When_SavedTogether()
    {
        var session = StoreFactory.NewSession(externalSessionId: "external");
        var record = new AgentEventRecord(0, session.Id, 0, "text", "{}", StoreFactory.At(1));
        var cursor = new ObservedLogCursor("/tmp/log.jsonl", session.Id, 12, 12, StoreFactory.At(1));

        await SaveAsync(database =>
        {
            database.AgentEvents.Add(record);
            database.ObservedLogCursors.Add(cursor);
            database.AgentSessions.Add(session);
        });

        using var verify = CreateDatabase();
        (await verify.AgentSessions.FindAsync(session.Id, CurrentCancellationToken)).Should().Be(session);
        (await verify.AgentEvents.ForSession(session.Id, 0, 10).ToListAsync(CurrentCancellationToken)).Should().Equal(record);
        (await verify.ObservedLogCursors.FindAsync(cursor.Path, CurrentCancellationToken)).Should().Be(cursor);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_RollBackEverything_When_AChangeFails()
    {
        var session = StoreFactory.NewSession(externalSessionId: "external");

        var save = () => SaveAsync(database =>
        {
            database.AgentSessions.Add(session);
            database.AgentEvents.Add(new AgentEventRecord(0, session.Id, 0, "text", "{}", StoreFactory.At(1)));
            database.ObservedLogCursors.Add(new ObservedLogCursor("/tmp/log.jsonl", Guid.NewGuid(), 12, 12, StoreFactory.At(1)));
        });

        await save.Should().ThrowAsync<StoreException>();
        using var verify = CreateDatabase();
        (await verify.AgentSessions.FindAsync(session.Id, CurrentCancellationToken)).Should().BeNull();
        (await verify.AgentEvents.ForSession(session.Id, 0, 10).ToListAsync(CurrentCancellationToken)).Should().BeEmpty();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_AcceptLaterWrites_When_APreviousSaveFailed()
    {
        using var database = CreateDatabase();
        database.ObservedLogCursors.Add(new ObservedLogCursor("/tmp/log.jsonl", Guid.NewGuid(), 0, 0, StoreFactory.At(1)));
        var failing = () => database.SaveChangesAsync(CurrentCancellationToken);
        await failing.Should().ThrowAsync<StoreException>();

        var later = StoreFactory.NewSession();
        database.AgentSessions.Add(later);
        await database.SaveChangesAsync(CurrentCancellationToken);

        using var verify = CreateDatabase();
        (await verify.AgentSessions.FindAsync(later.Id, CurrentCancellationToken)).Should().Be(later);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_SaveOnlyItsOwnUnitOfWork_When_AnotherHasPendingChanges()
    {
        using var database = CreateDatabase();
        using var other = CreateDatabase();
        var pending = StoreFactory.NewSession();
        var saved = StoreFactory.NewSession();

        other.AgentSessions.Add(pending);
        database.AgentSessions.Add(saved);
        await database.SaveChangesAsync(CurrentCancellationToken);
        var pendingBeforeOtherSave = await database.AgentSessions.FindAsync(pending.Id, CurrentCancellationToken);
        await other.SaveChangesAsync(CurrentCancellationToken);

        pendingBeforeOtherSave.Should().BeNull();
        using var verify = CreateDatabase();
        (await verify.AgentSessions.FindAsync(saved.Id, CurrentCancellationToken)).Should().Be(saved);
        (await verify.AgentSessions.FindAsync(pending.Id, CurrentCancellationToken)).Should().Be(pending);
    }
}
