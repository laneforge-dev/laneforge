using Laneforge.Core.Store.Sqlite;

namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class InstallationSetTests
{
    [Fact]
    public async Task GetAsync_Should_ReturnPersistentInstanceId_When_DatabaseIsReopened()
    {
        using var database = StoreTestDatabase.Create();

        var first = await database.Installation.FirstOrDefaultAsync(CancellationToken.None);
        using var reopened = StoreTestDatabase.Reopen(database.DatabasePath);
        var second = await reopened.Installation.FirstOrDefaultAsync(CancellationToken.None);

        first!.InstanceId.Should().NotBeEmpty();
        second.Should().Be(first);
        (await database.ExecuteScalarAsync("SELECT COUNT(*) FROM installation;")).Should().Be(1);
    }
}
