using Laneforge.Core.Store.Exceptions;

namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class LaneSetTests : StoreTestingBase
{
    [Fact]
    public async Task AddAsync_Should_RoundTripLane_When_NameIsNew()
    {
        var repository = await AddRepositoryAsync();
        var lane = StoreFactory.NewLane(repository.Id, "feature");

        await SaveAsync(database => database.Lanes.Add(lane));

        using var verify = CreateDatabase();
        (await verify.Lanes.FindAsync(lane.Id, CurrentCancellationToken)).Should().Be(lane);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_ThrowConflict_When_LaneNameExistsInRepository()
    {
        var repository = await AddRepositoryAsync();
        await AddLaneAsync(repository.Id, "feature");

        var act = () => SaveAsync(database => database.Lanes.Add(StoreFactory.NewLane(repository.Id, "feature")));

        await act.Should().ThrowAsync<StoreConflictException>();
        using var verify = CreateDatabase();
        (await verify.Lanes.ForRepository(repository.Id).ToListAsync(CurrentCancellationToken)).Should().ContainSingle();
    }

    [Fact]
    public async Task AddAsync_Should_AllowSameName_When_RepositoriesDiffer()
    {
        var first = await AddRepositoryAsync("/repos/a");
        var second = await AddRepositoryAsync("/repos/b");

        await AddLaneAsync(first.Id, "feature");
        await AddLaneAsync(second.Id, "feature");

        using var verify = CreateDatabase();
        (await verify.Lanes.ForRepository(first.Id).ToListAsync(CurrentCancellationToken)).Should().ContainSingle();
        (await verify.Lanes.ForRepository(second.Id).ToListAsync(CurrentCancellationToken)).Should().ContainSingle();
    }

    [Fact]
    public async Task ListAsync_Should_OrderByCreatedAt_When_SeveralLanesExist()
    {
        var repository = await AddRepositoryAsync();
        await AddLaneAsync(repository.Id, "late", 20);
        await AddLaneAsync(repository.Id, "early", 5);

        using var database = CreateDatabase();
        var lanes = await database.Lanes.ForRepository(repository.Id).ToListAsync(CurrentCancellationToken);

        lanes.Select(lane => lane.Name).Should().Equal("early", "late");
    }

    [Fact]
    public async Task RemoveAsync_Should_DeleteLane_When_RemovedTwice()
    {
        var repository = await AddRepositoryAsync();
        var lane = await AddLaneAsync(repository.Id, "feature");

        await SaveAsync(database => database.Lanes.Remove(lane));
        await SaveAsync(database => database.Lanes.Remove(lane));

        using var verify = CreateDatabase();
        (await verify.Lanes.FindAsync(lane.Id, CurrentCancellationToken)).Should().BeNull();
    }

    [Fact]
    public async Task RepositoryRemoveAsync_Should_CascadeLanes_When_RepositoryIsDeleted()
    {
        var repository = await AddRepositoryAsync();
        var lane = await AddLaneAsync(repository.Id, "feature");

        await SaveAsync(database => database.Repositories.Remove(repository));

        using var verify = CreateDatabase();
        (await verify.Lanes.FindAsync(lane.Id, CurrentCancellationToken)).Should().BeNull();
        (await verify.Lanes.ForRepository(repository.Id).ToListAsync(CurrentCancellationToken)).Should().BeEmpty();
    }
}
