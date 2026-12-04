namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class ResolvedPendingInputSetTests
{
    [Fact]
    public async Task NewestResolved_Should_ReturnNewestFirstWithinLimit_When_InputsAreStored()
    {
        using var database = StoreTestDatabase.Create();
        var session = StoreTestDatabase.NewSession();
        database.Sessions.Add(session);
        await database.SaveChangesAsync(CancellationToken.None);
        var oldest = Resolved(session.Id, "Old", 1);
        var newest = Resolved(session.Id, "New", 3);
        var middle = Resolved(session.Id, "Middle", 2) with { Decision = null, ToolName = null, Detail = null };
        database.ResolvedPendingInputs.Add(oldest);
        database.ResolvedPendingInputs.Add(newest);
        database.ResolvedPendingInputs.Add(middle);
        await database.SaveChangesAsync(CancellationToken.None);

        var inputs = await database.ResolvedPendingInputs.NewestResolved(2).ToListAsync(CancellationToken.None);

        inputs.Should().Equal(newest, middle);
    }

    [Fact]
    public async Task Remove_Should_DeleteResolvedInputs_When_SessionIsDeleted()
    {
        using var database = StoreTestDatabase.Create();
        var session = StoreTestDatabase.NewSession();
        database.Sessions.Add(session);
        await database.SaveChangesAsync(CancellationToken.None);
        database.ResolvedPendingInputs.Add(Resolved(session.Id, "Approve", 1));
        await database.SaveChangesAsync(CancellationToken.None);

        database.Sessions.Remove(session);
        await database.SaveChangesAsync(CancellationToken.None);

        (await database.ResolvedPendingInputs.NewestResolved(10).ToListAsync(CancellationToken.None)).Should().BeEmpty();
    }

    private static ResolvedPendingInput Resolved(Guid sessionId, string title, int minutes) =>
        new(
            Guid.NewGuid(),
            sessionId,
            "Approval",
            "Managed",
            "Answered",
            "Allow",
            title,
            "detail",
            null,
            "Bash",
            false,
            StoreTestDatabase.At(0),
            StoreTestDatabase.At(minutes));
}
