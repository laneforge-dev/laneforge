namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class ResolvedPendingInputSetTests : StoreTestingBase
{
    [Fact]
    public async Task NewestResolved_Should_ReturnNewestFirstWithinLimit_When_InputsAreStored()
    {
        var session = await AddSessionAsync();
        var oldest = Resolved(session.Id, "Old", 1);
        var newest = Resolved(session.Id, "New", 3);
        var middle = Resolved(session.Id, "Middle", 2) with { Decision = null, ToolName = null, Detail = null };
        await SaveAsync(database =>
        {
            database.ResolvedPendingInputs.Add(oldest);
            database.ResolvedPendingInputs.Add(newest);
            database.ResolvedPendingInputs.Add(middle);
        });

        using var database = CreateDatabase();
        var inputs = await database.ResolvedPendingInputs.NewestResolved(2).ToListAsync(CurrentCancellationToken);

        inputs.Should().Equal(newest, middle);
    }

    [Fact]
    public async Task Remove_Should_DeleteResolvedInputs_When_SessionIsDeleted()
    {
        var session = await AddSessionAsync();
        await AddAsync(database => database.ResolvedPendingInputs, Resolved(session.Id, "Approve", 1));

        await SaveAsync(database => database.AgentSessions.Remove(session));

        using var verify = CreateDatabase();
        (await verify.ResolvedPendingInputs.NewestResolved(10).ToListAsync(CurrentCancellationToken)).Should().BeEmpty();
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
            StoreFactory.At(0),
            StoreFactory.At(minutes));
}
