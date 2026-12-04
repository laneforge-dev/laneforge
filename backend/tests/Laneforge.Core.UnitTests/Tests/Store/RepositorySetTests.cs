using Laneforge.Core.Store.Exceptions;

namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class RepositorySetTests
{
    [Fact]
    public async Task SaveChangesAsync_Should_RoundTripAllFields_When_RepositoryIsAdded()
    {
        using var database = StoreTestDatabase.Create();
        var repository = new StoredRepository(
            Guid.NewGuid(),
            "/repos/app",
            "app",
            "develop",
            new DateTimeOffset(2026, 11, 22, 12, 30, 15, 123, TimeSpan.FromHours(2)).AddTicks(4567));

        database.Repositories.Add(repository);
        await database.SaveChangesAsync(CancellationToken.None);
        var found = await database.Repositories.FindAsync(repository.Id, CancellationToken.None);

        found.Should().Be(repository);
        found!.RegisteredAt.UtcTicks.Should().Be(repository.RegisteredAt.UtcTicks);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_ThrowConflictAndKeepExisting_When_PathAlreadyRegistered()
    {
        using var database = StoreTestDatabase.Create();
        var first = StoreTestDatabase.NewRepository("/repos/app", "first");
        database.Repositories.Add(first);
        await database.SaveChangesAsync(CancellationToken.None);

        database.Repositories.Add(StoreTestDatabase.NewRepository("/repos/app", "second"));
        var act = () => database.SaveChangesAsync(CancellationToken.None);

        await act.Should().ThrowAsync<StoreConflictException>();
        (await database.Repositories.FindByPathAsync("/repos/app", CancellationToken.None)).Should().Be(first);
        (await database.Repositories.OrderByName().ToListAsync(CancellationToken.None)).Should().ContainSingle();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_AddOnlyOnce_When_FlowsAddSamePathInParallel()
    {
        using var database = StoreTestDatabase.Create();

        var results = await Task.WhenAll(Enumerable.Range(0, 16).Select(index => Task.Run(async () =>
        {
            database.Repositories.Add(StoreTestDatabase.NewRepository("/repos/app", $"repo-{index}"));
            try
            {
                await database.SaveChangesAsync(CancellationToken.None);
                return true;
            }
            catch (StoreConflictException)
            {
                return false;
            }
        })));

        results.Count(added => added).Should().Be(1);
        (await database.Repositories.OrderByName().ToListAsync(CancellationToken.None)).Should().ContainSingle();
    }

    [Fact]
    public async Task ListAsync_Should_OrderByName_When_SeveralRepositoriesExist()
    {
        using var database = StoreTestDatabase.Create();
        database.Repositories.Add(StoreTestDatabase.NewRepository("/repos/c", "charlie"));
        await database.SaveChangesAsync(CancellationToken.None);
        database.Repositories.Add(StoreTestDatabase.NewRepository("/repos/a", "Alpha"));
        await database.SaveChangesAsync(CancellationToken.None);
        database.Repositories.Add(StoreTestDatabase.NewRepository("/repos/b", "bravo"));
        await database.SaveChangesAsync(CancellationToken.None);

        var repositories = await database.Repositories.OrderByName().ToListAsync(CancellationToken.None);

        repositories.Select(repository => repository.Name).Should().Equal("Alpha", "bravo", "charlie");
    }

    [Fact]
    public async Task ListAsync_Should_ReturnEmptyList_When_NoRepositoryExists()
    {
        using var database = StoreTestDatabase.Create();

        var repositories = await database.Repositories.OrderByName().ToListAsync(CancellationToken.None);

        repositories.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public async Task FindByPathAsync_Should_ReturnNull_When_PathIsUnknown()
    {
        using var database = StoreTestDatabase.Create();
        var repository = StoreTestDatabase.NewRepository("/repos/app");
        database.Repositories.Add(repository);
        await database.SaveChangesAsync(CancellationToken.None);

        var found = await database.Repositories.FindByPathAsync("/repos/app", CancellationToken.None);
        var missing = await database.Repositories.FindByPathAsync("/repos/other", CancellationToken.None);

        found.Should().Be(repository);
        missing.Should().BeNull();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_DeleteRepository_When_RemovedTwice()
    {
        using var database = StoreTestDatabase.Create();
        var repository = StoreTestDatabase.NewRepository("/repos/app");
        database.Repositories.Add(repository);
        await database.SaveChangesAsync(CancellationToken.None);

        database.Repositories.Remove(repository);
        await database.SaveChangesAsync(CancellationToken.None);
        database.Repositories.Remove(repository);
        await database.SaveChangesAsync(CancellationToken.None);

        (await database.Repositories.FindAsync(repository.Id, CancellationToken.None)).Should().BeNull();
    }
}
