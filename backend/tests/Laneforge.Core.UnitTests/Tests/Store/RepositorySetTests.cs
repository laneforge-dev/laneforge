using Laneforge.Core.Store.Exceptions;

namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class RepositorySetTests : StoreTestingBase
{
    [Fact]
    public async Task SaveChangesAsync_Should_RoundTripAllFields_When_RepositoryIsAdded()
    {
        var repository = new StoredRepository(
            Guid.NewGuid(),
            "/repos/app",
            "app",
            "develop",
            new DateTimeOffset(2026, 11, 22, 12, 30, 15, 123, TimeSpan.FromHours(2)).AddTicks(4567));

        await SaveAsync(database => database.Repositories.Add(repository));

        using var verify = CreateDatabase();
        var found = await verify.Repositories.FindAsync(repository.Id, CurrentCancellationToken);
        found.Should().Be(repository);
        found!.RegisteredAt.UtcTicks.Should().Be(repository.RegisteredAt.UtcTicks);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_ThrowConflictAndKeepExisting_When_PathAlreadyRegistered()
    {
        var first = await AddRepositoryAsync("/repos/app", "first");

        var act = () => AddRepositoryAsync("/repos/app", "second");

        await act.Should().ThrowAsync<StoreConflictException>();
        using var verify = CreateDatabase();
        (await verify.Repositories.FindByPathAsync("/repos/app", CurrentCancellationToken)).Should().Be(first);
        (await verify.Repositories.OrderByName().ToListAsync(CurrentCancellationToken)).Should().ContainSingle();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_AddOnlyOnce_When_UnitsOfWorkAddSamePathInParallel()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 16).Select(index => Task.Run(async () =>
        {
            try
            {
                await AddRepositoryAsync("/repos/app", $"repo-{index}");
                return true;
            }
            catch (StoreConflictException)
            {
                return false;
            }
        })));

        results.Count(added => added).Should().Be(1);
        using var verify = CreateDatabase();
        (await verify.Repositories.OrderByName().ToListAsync(CurrentCancellationToken)).Should().ContainSingle();
    }

    [Fact]
    public async Task ListAsync_Should_OrderByName_When_SeveralRepositoriesExist()
    {
        await AddRepositoryAsync("/repos/c", "charlie");
        await AddRepositoryAsync("/repos/a", "Alpha");
        await AddRepositoryAsync("/repos/b", "bravo");

        using var database = CreateDatabase();
        var repositories = await database.Repositories.OrderByName().ToListAsync(CurrentCancellationToken);

        repositories.Select(repository => repository.Name).Should().Equal("Alpha", "bravo", "charlie");
    }

    [Fact]
    public async Task ListAsync_Should_ReturnEmptyList_When_NoRepositoryExists()
    {
        using var database = CreateDatabase();

        var repositories = await database.Repositories.OrderByName().ToListAsync(CurrentCancellationToken);

        repositories.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public async Task FindByPathAsync_Should_ReturnNull_When_PathIsUnknown()
    {
        var repository = await AddRepositoryAsync();

        using var database = CreateDatabase();
        var found = await database.Repositories.FindByPathAsync("/repos/app", CurrentCancellationToken);
        var missing = await database.Repositories.FindByPathAsync("/repos/other", CurrentCancellationToken);

        found.Should().Be(repository);
        missing.Should().BeNull();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_DeleteRepository_When_RemovedTwice()
    {
        var repository = await AddRepositoryAsync();

        await SaveAsync(database => database.Repositories.Remove(repository));
        await SaveAsync(database => database.Repositories.Remove(repository));

        using var verify = CreateDatabase();
        (await verify.Repositories.FindAsync(repository.Id, CurrentCancellationToken)).Should().BeNull();
    }
}
