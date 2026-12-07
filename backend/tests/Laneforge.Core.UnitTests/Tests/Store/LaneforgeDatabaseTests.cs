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
        version.Should().Be(10);
        LaneforgeSchema.LatestVersion.Should().Be(10);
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
    [InlineData(1)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(11)]
    public void Initialize_Should_RejectNoncanonicalVersion(int version)
    {
        TestDatabase.Seed(raw => raw.Pragmas.UserVersion = version);

        var initialize = () => TestDatabase.Initialize();

        initialize.Should().Throw<InvalidOperationException>()
            .WithMessage($"*{version}*{LaneforgeSchema.LatestVersion}*");
    }

    [Fact]
    public void Initialize_Should_RejectUnversionedNonemptyDatabase()
    {
        TestDatabase.Seed(raw => raw.Execute("CREATE TABLE legacy (id INTEGER NOT NULL PRIMARY KEY);"));

        var initialize = () => TestDatabase.Initialize();

        initialize.Should().Throw<InvalidOperationException>()
            .WithMessage($"*0*{LaneforgeSchema.LatestVersion}*");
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
