using Laneforge.Core.Store.Exceptions;

namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class LaneSetTests
{
    [Fact]
    public async Task AddAsync_Should_RoundTripLane_When_NameIsNew()
    {
        using var database = StoreTestDatabase.Create();
        var repository = await AddRepositoryAsync(database, "/repos/app");
        var lane = StoreTestDatabase.NewLane(repository.Id, "feature");

        database.Lanes.Add(lane);
        await database.SaveChangesAsync(CancellationToken.None);

        (await database.Lanes.FindAsync(lane.Id, CancellationToken.None)).Should().Be(lane);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_ThrowConflict_When_LaneNameExistsInRepository()
    {
        using var database = StoreTestDatabase.Create();
        var repository = await AddRepositoryAsync(database, "/repos/app");
        database.Lanes.Add(StoreTestDatabase.NewLane(repository.Id, "feature"));
        await database.SaveChangesAsync(CancellationToken.None);

        database.Lanes.Add(StoreTestDatabase.NewLane(repository.Id, "feature"));
        var act = () => database.SaveChangesAsync(CancellationToken.None);

        await act.Should().ThrowAsync<StoreConflictException>();
        (await database.Lanes.ForRepository(repository.Id).ToListAsync(CancellationToken.None)).Should().ContainSingle();
    }

    [Fact]
    public async Task AddAsync_Should_AllowSameName_When_RepositoriesDiffer()
    {
        using var database = StoreTestDatabase.Create();
        var first = await AddRepositoryAsync(database, "/repos/a");
        var second = await AddRepositoryAsync(database, "/repos/b");

        database.Lanes.Add(StoreTestDatabase.NewLane(first.Id, "feature"));
        await database.SaveChangesAsync(CancellationToken.None);
        database.Lanes.Add(StoreTestDatabase.NewLane(second.Id, "feature"));
        await database.SaveChangesAsync(CancellationToken.None);

        (await database.Lanes.ForRepository(first.Id).ToListAsync(CancellationToken.None)).Should().ContainSingle();
        (await database.Lanes.ForRepository(second.Id).ToListAsync(CancellationToken.None)).Should().ContainSingle();
    }

    [Fact]
    public async Task ListAsync_Should_OrderByCreatedAt_When_SeveralLanesExist()
    {
        using var database = StoreTestDatabase.Create();
        var repository = await AddRepositoryAsync(database, "/repos/app");
        database.Lanes.Add(StoreTestDatabase.NewLane(repository.Id, "late", 20));
        await database.SaveChangesAsync(CancellationToken.None);
        database.Lanes.Add(StoreTestDatabase.NewLane(repository.Id, "early", 5));
        await database.SaveChangesAsync(CancellationToken.None);

        var lanes = await database.Lanes.ForRepository(repository.Id).ToListAsync(CancellationToken.None);

        lanes.Select(lane => lane.Name).Should().Equal("early", "late");
    }

    [Fact]
    public async Task RemoveAsync_Should_DeleteLane_When_LaneExists()
    {
        using var database = StoreTestDatabase.Create();
        var repository = await AddRepositoryAsync(database, "/repos/app");
        var lane = StoreTestDatabase.NewLane(repository.Id, "feature");
        database.Lanes.Add(lane);
        await database.SaveChangesAsync(CancellationToken.None);

        database.Lanes.Remove(lane);
        await database.SaveChangesAsync(CancellationToken.None);
        database.Lanes.Remove(lane);
        await database.SaveChangesAsync(CancellationToken.None);

        (await database.Lanes.FindAsync(lane.Id, CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task RepositoryRemoveAsync_Should_CascadeLanes_When_RepositoryIsDeleted()
    {
        using var database = StoreTestDatabase.Create();
        var repository = await AddRepositoryAsync(database, "/repos/app");
        var lane = StoreTestDatabase.NewLane(repository.Id, "feature");
        database.Lanes.Add(lane);
        await database.SaveChangesAsync(CancellationToken.None);

        database.Repositories.Remove(repository);
        await database.SaveChangesAsync(CancellationToken.None);

        (await database.Lanes.FindAsync(lane.Id, CancellationToken.None)).Should().BeNull();
        (await database.Lanes.ForRepository(repository.Id).ToListAsync(CancellationToken.None)).Should().BeEmpty();
    }

    private static async Task<StoredRepository> AddRepositoryAsync(StoreTestDatabase database, string path)
    {
        var repository = StoreTestDatabase.NewRepository(path);
        database.Repositories.Add(repository);
        await database.SaveChangesAsync(CancellationToken.None);
        return repository;
    }
}
