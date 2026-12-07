namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class AgentEventSetTests : StoreTestingBase
{
    [Fact]
    public async Task AppendAsync_Should_NumberSequencePerSession_When_SessionsInterleave()
    {
        var first = await AddSessionAsync();
        var second = await AddSessionAsync();

        var a1 = await AppendAsync(first.Id, "a1");
        var b1 = await AppendAsync(second.Id, "b1");
        var a2 = await AppendAsync(first.Id, "a2");

        a1.Sequence.Should().Be(1);
        b1.Sequence.Should().Be(1);
        a2.Sequence.Should().Be(2);
        a2.Id.Should().BeGreaterThan(b1.Id);
    }

    [Fact]
    public async Task LatestForSession_Should_ReturnNewestEventsBeforeSequence_When_BeforeIsSet()
    {
        var session = await AddSessionAsync();
        var other = await AddSessionAsync();
        for (var index = 1; index <= 5; index++)
        {
            await AppendAsync(session.Id, $"e{index}");
        }

        await AppendAsync(other.Id, "other");

        using var database = CreateDatabase();
        var newest = await database.AgentEvents.LatestForSession(session.Id, 0, 2).ToListAsync(CurrentCancellationToken);
        var older = await database.AgentEvents.LatestForSession(session.Id, 4, 2).ToListAsync(CurrentCancellationToken);

        newest.Select(record => record.Sequence).Should().Equal(5, 4);
        older.Select(record => record.Sequence).Should().Equal(3, 2);
    }

    [Fact]
    public async Task AppendAsync_Should_AssignUniqueSequences_When_UnitsOfWorkAppendInParallel()
    {
        var session = await AddSessionAsync();

        var events = await Task.WhenAll(Enumerable.Range(0, 20).Select(index => Task.Run(() =>
            AppendAsync(session.Id, $"event-{index}"))));

        events.Select(record => record.Sequence).Should().BeEquivalentTo(Enumerable.Range(1, 20).Select(value => (long)value));
    }

    [Fact]
    public async Task AppendAsync_Should_RoundTripEvent_When_Listed()
    {
        var session = await AddSessionAsync();

        var appended = await AppendAsync(session.Id, "assistant", """{"text":"hello"}""", 3);

        using var database = CreateDatabase();
        var listed = await database.AgentEvents.ForSession(session.Id, 0, 10).ToListAsync(CurrentCancellationToken);
        listed.Should().Equal(appended);
        appended.Payload.Should().Be("""{"text":"hello"}""");
    }

    [Fact]
    public async Task ListAsync_Should_PageWithAfterSequenceAndLimit_When_ManyEventsExist()
    {
        var session = await AddSessionAsync();
        for (var index = 1; index <= 5; index++)
        {
            await AppendAsync(session.Id, $"event-{index}");
        }

        using var database = CreateDatabase();
        var firstPage = await database.AgentEvents.ForSession(session.Id, 0, 2).ToListAsync(CurrentCancellationToken);
        var secondPage = await database.AgentEvents.ForSession(session.Id, firstPage[^1].Sequence, 2).ToListAsync(CurrentCancellationToken);
        var lastPage = await database.AgentEvents.ForSession(session.Id, 4, 10).ToListAsync(CurrentCancellationToken);
        var emptyPage = await database.AgentEvents.ForSession(session.Id, 5, 10).ToListAsync(CurrentCancellationToken);

        firstPage.Select(record => record.Sequence).Should().Equal(1, 2);
        secondPage.Select(record => record.Sequence).Should().Equal(3, 4);
        lastPage.Select(record => record.Kind).Should().Equal("event-5");
        emptyPage.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public async Task ListAsync_Should_CascadeEvents_When_SessionIsDeleted()
    {
        var session = await AddSessionAsync();
        await AppendAsync(session.Id, "event");

        using (var database = CreateDatabase())
        {
            database.AgentSessions.Remove(session);
            await database.SaveChangesAsync(CurrentCancellationToken);
        }

        (await CountRowsAsync("agent_events")).Should().Be(0);
        using var verify = CreateDatabase();
        (await verify.AgentEvents.ForSession(session.Id, 0, 10).ToListAsync(CurrentCancellationToken)).Should().BeEmpty();
    }

    private Task<AgentEventRecord> AppendAsync(Guid sessionId, string kind, string payload = "{}", int minutes = 0) =>
        AddAsync(database => database.AgentEvents, StoreFactory.NewEvent(sessionId, kind, payload, minutes));
}
