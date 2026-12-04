namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class ObservedLogCursorSetTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FindAsync_Should_ReturnNull_When_PathIsUnknown()
    {
        using var database = StoreTestDatabase.Create();

        (await database.Cursors.FindAsync("/logs/missing.jsonl", Token)).Should().BeNull();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_InsertThenUpdate_When_PathIsWrittenTwice()
    {
        using var database = StoreTestDatabase.Create();
        var session = StoreTestDatabase.NewSession();
        database.Sessions.Add(session);
        await database.SaveChangesAsync(Token);
        var first = new ObservedLogCursor("/logs/a.jsonl", session.Id, 100, 120, StoreTestDatabase.At(1));
        var second = first with { Offset = 300, Length = 300, UpdatedAt = StoreTestDatabase.At(2) };

        database.Cursors.Add(first);
        await database.SaveChangesAsync(Token);
        database.Cursors.Update(second);
        await database.SaveChangesAsync(Token);

        (await database.Cursors.FindAsync("/logs/a.jsonl", Token)).Should().Be(second);
        (await database.ExecuteScalarAsync("SELECT COUNT(*) FROM observed_log_cursors;")).Should().Be(1);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_Throw_When_SessionDoesNotExist()
    {
        using var database = StoreTestDatabase.Create();
        database.Cursors.Add(new ObservedLogCursor("/logs/b.jsonl", Guid.NewGuid(), 0, 0, StoreTestDatabase.At(0)));

        var act = () => database.SaveChangesAsync(Token);

        await act.Should().ThrowAsync<Laneforge.Core.Store.Exceptions.StoreException>();
    }
}
