namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class AgentEventSetTests
{
    [Fact]
    public async Task AppendAsync_Should_NumberSequencePerSession_When_SessionsInterleave()
    {
        using var database = StoreTestDatabase.Create();
        var first = await AddSessionAsync(database);
        var second = await AddSessionAsync(database);

        var a1 = await AppendAsync(database, first.Id, "a1");
        var b1 = await AppendAsync(database, second.Id, "b1");
        var a2 = await AppendAsync(database, first.Id, "a2");

        a1.Sequence.Should().Be(1);
        b1.Sequence.Should().Be(1);
        a2.Sequence.Should().Be(2);
        a2.Id.Should().BeGreaterThan(b1.Id);
    }

    [Fact]
    public async Task LatestForSession_Should_ReturnNewestEventsBeforeSequence_When_BeforeIsSet()
    {
        using var database = StoreTestDatabase.Create();
        var session = await AddSessionAsync(database);
        var other = await AddSessionAsync(database);
        for (var index = 1; index <= 5; index++)
        {
            await AppendAsync(database, session.Id, $"e{index}");
        }

        await AppendAsync(database, other.Id, "other");

        var newest = await database.Events.LatestForSession(session.Id, 0, 2).ToListAsync(CancellationToken.None);
        var older = await database.Events.LatestForSession(session.Id, 4, 2).ToListAsync(CancellationToken.None);

        newest.Select(record => record.Sequence).Should().Equal(5, 4);
        older.Select(record => record.Sequence).Should().Equal(3, 2);
    }

    [Fact]
    public async Task AppendAsync_Should_AssignUniqueSequences_When_CalledInParallel()
    {
        using var database = StoreTestDatabase.Create();
        var session = await AddSessionAsync(database);

        var events = await Task.WhenAll(Enumerable.Range(0, 20).Select(index => Task.Run(() =>
            AppendAsync(database, session.Id, $"event-{index}"))));

        events.Select(record => record.Sequence).Should().BeEquivalentTo(Enumerable.Range(1, 20).Select(value => (long)value));
    }

    [Fact]
    public async Task AppendAsync_Should_RoundTripEvent_When_Listed()
    {
        using var database = StoreTestDatabase.Create();
        var session = await AddSessionAsync(database);

        var appended = await AppendAsync(database, session.Id, "assistant", """{"text":"hello"}""", StoreTestDatabase.At(3));
        var listed = await database.Events.ForSession(session.Id, 0, 10).ToListAsync(CancellationToken.None);

        listed.Should().Equal(appended);
        appended.Payload.Should().Be("""{"text":"hello"}""");
    }

    [Fact]
    public async Task ListAsync_Should_PageWithAfterSequenceAndLimit_When_ManyEventsExist()
    {
        using var database = StoreTestDatabase.Create();
        var session = await AddSessionAsync(database);
        for (var index = 1; index <= 5; index++)
        {
            await AppendAsync(database, session.Id, $"event-{index}");
        }

        var firstPage = await database.Events.ForSession(session.Id, 0, 2).ToListAsync(CancellationToken.None);
        var secondPage = await database.Events.ForSession(session.Id, firstPage[^1].Sequence, 2).ToListAsync(CancellationToken.None);
        var lastPage = await database.Events.ForSession(session.Id, 4, 10).ToListAsync(CancellationToken.None);
        var emptyPage = await database.Events.ForSession(session.Id, 5, 10).ToListAsync(CancellationToken.None);

        firstPage.Select(record => record.Sequence).Should().Equal(1, 2);
        secondPage.Select(record => record.Sequence).Should().Equal(3, 4);
        lastPage.Select(record => record.Kind).Should().Equal("event-5");
        emptyPage.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public async Task ListAsync_Should_CascadeEvents_When_SessionIsDeleted()
    {
        using var database = StoreTestDatabase.Create();
        var session = await AddSessionAsync(database);
        await AppendAsync(database, session.Id, "event");

        await database.ExecuteAsync($"DELETE FROM agent_sessions WHERE id = '{session.Id:D}';");

        (await database.ExecuteScalarAsync("SELECT COUNT(*) FROM agent_events;")).Should().Be(0);
        (await database.Events.ForSession(session.Id, 0, 10).ToListAsync(CancellationToken.None)).Should().BeEmpty();
    }

    private static async Task<AgentSession> AddSessionAsync(StoreTestDatabase database)
    {
        var session = StoreTestDatabase.NewSession();
        database.Sessions.Add(session);
        await database.SaveChangesAsync(CancellationToken.None);
        return session;
    }

    private static async Task<AgentEventRecord> AppendAsync(
        StoreTestDatabase database,
        Guid sessionId,
        string kind,
        string payload = "{}",
        DateTimeOffset? createdAt = null)
    {
        var record = new AgentEventRecord(0, sessionId, 0, kind, payload, createdAt ?? StoreTestDatabase.At(0));
        database.Events.Add(record);
        await database.SaveChangesAsync(CancellationToken.None);
        return record;
    }
}
