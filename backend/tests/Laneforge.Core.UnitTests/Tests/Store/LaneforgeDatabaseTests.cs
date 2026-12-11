using Laneforge.Core.Store.Sqlite;

namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class LaneforgeDatabaseTests : StoreTestingBase
{
    [Fact]
    public void Initialize_Should_CreateFolderAndSetLatestVersion_When_DatabaseDoesNotExist()
    {
        using var database = CreateDatabase();

        var version = database.Connection.Pragmas.UserVersion;

        File.Exists(TestDatabase.DatabasePath).Should().BeTrue();
        version.Should().Be(15);
        LaneforgeSchema.LatestVersion.Should().Be(15);
    }

    [Fact]
    public void Connection_Should_UseWalForeignKeysAndBusyTimeout_When_Opened()
    {
        using var database = CreateDatabase();

        var pragmas = database.Connection.Pragmas;

        pragmas.JournalMode.ToString().Should().BeEquivalentTo("wal");
        pragmas.ForeignKeys.Should().BeTrue();
        pragmas.BusyTimeout.Should().Be(30_000);
    }

    [Fact]
    public async Task CreateDatabase_Should_SeeDataAndVersion_When_AnotherUnitOfWorkSaved()
    {
        var repository = await AddRepositoryAsync();

        using var database = CreateDatabase();

        database.Connection.Pragmas.UserVersion.Should().Be(LaneforgeSchema.LatestVersion);
        (await database.Repositories.FindAsync(repository.Id, CurrentCancellationToken)).Should().Be(repository);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(14)]
    [InlineData(16)]
    public async Task Initialize_Should_RecreateDatabase_When_VersionDiffers(int version)
    {
        TestDatabase.Seed(raw =>
        {
            raw.Execute("CREATE TABLE legacy (id INTEGER NOT NULL PRIMARY KEY);");
            raw.Execute("CREATE TABLE repositories (id TEXT NOT NULL PRIMARY KEY, stale TEXT NULL);");
            raw.Execute("CREATE TABLE lanes (id TEXT NOT NULL PRIMARY KEY, repository_id TEXT NOT NULL REFERENCES repositories (id));");
            raw.Execute("INSERT INTO repositories (id) VALUES ('old');");
            raw.Execute("INSERT INTO lanes (id, repository_id) VALUES ('lane', 'old');");
            raw.Pragmas.UserVersion = version;
        });

        var repository = await AddRepositoryAsync();

        using var database = CreateDatabase();
        database.Connection.Pragmas.UserVersion.Should().Be(LaneforgeSchema.LatestVersion);
        database.Connection.Pragmas.ForeignKeys.Should().BeTrue();
        database.Connection.ExecuteScalar<long>("SELECT COUNT(*) FROM sqlite_schema WHERE name = 'legacy';").Should().Be(0);
        (await database.Repositories.FindAsync(repository.Id, CurrentCancellationToken)).Should().Be(repository);
        database.Connection.ExecuteScalar<long>("SELECT COUNT(*) FROM repositories;").Should().Be(1);
    }

    [Fact]
    public void CreateDatabase_Should_LeaveSchemaUntouched_When_NotInitialized()
    {
        using var database = TestDatabase.CreateDatabase();

        database.Connection.Pragmas.UserVersion.Should().Be(0);
    }

    [Fact]
    public void Initialize_Should_ApplySchemaOnlyOnce_When_CalledAgain()
    {
        TestDatabase.Initialize();
        TestDatabase.Seed(raw => raw.Pragmas.UserVersion = 1);

        var again = () => TestDatabase.Initialize();

        again.Should().NotThrow();
    }

    [Fact]
    public void Dispose_Should_ReturnConnectionForTheNextUnitOfWork_When_UnitOfWorkEnds()
    {
        LaneforgeConnection first;
        using (var database = CreateDatabase())
        {
            first = database.Connection;
        }

        using var next = CreateDatabase();

        next.Connection.Should().BeSameAs(first);
    }

    [Fact]
    public void CreateDatabase_Should_UseSeparateConnections_When_UnitsOfWorkOverlap()
    {
        using var first = CreateDatabase();
        using var second = CreateDatabase();

        second.Connection.Should().NotBeSameAs(first.Connection);
    }

    [Fact]
    public void Connection_Should_Throw_When_UnitOfWorkIsDisposed()
    {
        var database = CreateDatabase();
        database.Dispose();

        var connection = () => database.Connection;

        connection.Should().Throw<ObjectDisposedException>();
    }
}
