using Laneforge.Core.Store.Exceptions;

namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class ObservedLogCursorSetTests : StoreTestingBase
{
    [Fact]
    public async Task FindAsync_Should_ReturnNull_When_PathIsUnknown()
    {
        using var database = CreateDatabase();

        (await database.ObservedLogCursors.FindAsync("/logs/missing.jsonl", CurrentCancellationToken)).Should().BeNull();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_InsertThenUpdate_When_PathIsWrittenTwice()
    {
        var session = await AddSessionAsync();
        var first = new ObservedLogCursor("/logs/a.jsonl", session.Id, 100, 120, StoreFactory.At(1));
        var second = first with { Offset = 300, Length = 300, UpdatedAt = StoreFactory.At(2) };

        await SaveAsync(database => database.ObservedLogCursors.Add(first));
        await SaveAsync(database => database.ObservedLogCursors.Update(second));

        using var verify = CreateDatabase();
        (await verify.ObservedLogCursors.FindAsync("/logs/a.jsonl", CurrentCancellationToken)).Should().Be(second);
        (await CountRowsAsync("observed_log_cursors")).Should().Be(1);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_Throw_When_SessionDoesNotExist()
    {
        var act = () => SaveAsync(database =>
            database.ObservedLogCursors.Add(new ObservedLogCursor("/logs/b.jsonl", Guid.NewGuid(), 0, 0, StoreFactory.At(0))));

        await act.Should().ThrowAsync<StoreException>();
    }
}
