namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class UsageLimitSnapshotSetTests : StoreTestingBase
{
    private static readonly DateTimeOffset FetchedAt = new(2026, 12, 7, 18, 0, 0, TimeSpan.FromHours(1));

    [Fact]
    public async Task FindAsync_Should_ReturnNull_When_NothingIsStored()
    {
        using var database = CreateDatabase();

        (await database.UsageLimitSnapshots.FindAsync(AgentVendor.Codex, CurrentCancellationToken)).Should().BeNull();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_StoreOneSnapshotPerProvider_When_ChangesAreStaged()
    {
        var claude = new UsageLimitSnapshot(AgentVendor.ClaudeCode, """{"state":"available"}""", FetchedAt);
        var codex = new UsageLimitSnapshot(AgentVendor.Codex, """{"state":"available"}""", FetchedAt);
        await SaveAsync(database =>
        {
            database.UsageLimitSnapshots.Add(claude);
            database.UsageLimitSnapshots.Add(codex);
        });

        await SaveAsync(database => database.UsageLimitSnapshots.Update(codex with { Payload = """{"state":"stale"}""" }));

        using var verify = CreateDatabase();
        (await verify.UsageLimitSnapshots.FindAsync(AgentVendor.ClaudeCode, CurrentCancellationToken)).Should().Be(claude);
        var stored = await verify.UsageLimitSnapshots.FindAsync(AgentVendor.Codex, CurrentCancellationToken);
        stored!.Payload.Should().Be("""{"state":"stale"}""");
        stored.FetchedAt.Should().Be(FetchedAt);
        stored.FetchedAt.Offset.Should().Be(TimeSpan.Zero);
    }
}
