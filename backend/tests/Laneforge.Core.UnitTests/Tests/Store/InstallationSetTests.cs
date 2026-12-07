namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class InstallationSetTests : StoreTestingBase
{
    [Fact]
    public async Task GetAsync_Should_ReturnPersistentInstanceId_When_ReadByAnotherUnitOfWork()
    {
        Installation? first;
        using (var database = CreateDatabase())
        {
            first = await database.Installation.FirstOrDefaultAsync(CurrentCancellationToken);
        }

        using var verify = CreateDatabase();
        var second = await verify.Installation.FirstOrDefaultAsync(CurrentCancellationToken);

        first!.InstanceId.Should().NotBeEmpty();
        second.Should().Be(first);
        (await CountRowsAsync("installation")).Should().Be(1);
    }
}
