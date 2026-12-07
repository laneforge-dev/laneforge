using Laneforge.Core.Store.Exceptions;

namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class SaveChangesTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SaveChangesAsync_Should_PersistSessionEventsAndCursorTogether()
    {
        using var database = StoreTestDatabase.Create();
        var session = StoreTestDatabase.NewSession(externalSessionId: "external");
        var record = new AgentEventRecord(0, session.Id, 0, "text", "{\"text\":\"hello\"}", StoreTestDatabase.At(1));
        var cursor = new ObservedLogCursor("/tmp/log.jsonl", session.Id, 12, 12, StoreTestDatabase.At(1));

        database.Sessions.Add(session);
        database.Events.Add(record);
        database.Cursors.Add(cursor);
        await database.SaveChangesAsync(Token);

        record.Sequence.Should().Be(1);
        record.Id.Should().BePositive();
        (await database.Sessions.FindAsync(session.Id, Token)).Should().Be(session);
        (await database.Events.ForSession(session.Id, 0, 10).ToListAsync(Token)).Should().Equal(record);
        (await database.Cursors.FindAsync(cursor.Path, Token)).Should().Be(cursor);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_RollBackEverything_When_AChangeFails()
    {
        using var database = StoreTestDatabase.Create();
        var session = StoreTestDatabase.NewSession(externalSessionId: "external");
        database.Sessions.Add(session);
        database.Events.Add(new AgentEventRecord(0, session.Id, 0, "text", "{}", StoreTestDatabase.At(1)));
        database.Cursors.Add(new ObservedLogCursor("/tmp/log.jsonl", Guid.NewGuid(), 12, 12, StoreTestDatabase.At(1)));

        var save = () => database.SaveChangesAsync(Token);

        await save.Should().ThrowAsync<StoreException>();
        (await database.Sessions.FindAsync(session.Id, Token)).Should().BeNull();
        (await database.Events.ForSession(session.Id, 0, 10).ToListAsync(Token)).Should().BeEmpty();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_AcceptLaterWrites_When_APreviousSaveFailed()
    {
        using var database = StoreTestDatabase.Create();
        database.Cursors.Add(new ObservedLogCursor("/tmp/log.jsonl", Guid.NewGuid(), 0, 0, StoreTestDatabase.At(1)));
        var failing = () => database.SaveChangesAsync(Token);
        await failing.Should().ThrowAsync<StoreException>();

        var later = StoreTestDatabase.NewSession();
        await Task.Run(async () =>
        {
            database.Sessions.Add(later);
            await database.SaveChangesAsync(Token);
        }, Token).WaitAsync(TimeSpan.FromSeconds(10), Token);

        (await database.Sessions.FindAsync(later.Id, Token)).Should().Be(later);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_SaveOnlyItsOwnInstance_When_AnotherInstanceHasPendingChanges()
    {
        using var database = StoreTestDatabase.Create();
        using var other = StoreTestDatabase.Open(database.DatabasePath);
        var pending = StoreTestDatabase.NewSession();
        var saved = StoreTestDatabase.NewSession();

        other.AgentSessions.Add(pending);
        database.Sessions.Add(saved);
        await database.SaveChangesAsync(Token);
        var pendingBeforeOtherSave = await database.Sessions.FindAsync(pending.Id, Token);
        await other.SaveChangesAsync(Token);

        pendingBeforeOtherSave.Should().BeNull();
        (await database.Sessions.FindAsync(saved.Id, Token)).Should().Be(saved);
        (await database.Sessions.FindAsync(pending.Id, Token)).Should().Be(pending);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_SaveChangesFromEveryFlow_When_TheyShareOneInstance()
    {
        using var database = StoreTestDatabase.Create();
        var first = StoreTestDatabase.NewSession();
        var second = StoreTestDatabase.NewSession();

        await Task.Run(() => database.Sessions.Add(first), Token);
        database.Sessions.Add(second);
        await database.SaveChangesAsync(Token);

        (await database.Sessions.FindAsync(first.Id, Token)).Should().Be(first);
        (await database.Sessions.FindAsync(second.Id, Token)).Should().Be(second);
    }
}
