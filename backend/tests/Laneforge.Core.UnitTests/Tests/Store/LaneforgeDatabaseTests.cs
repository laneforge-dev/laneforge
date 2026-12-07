using Laneforge.Core.Store.Options;
using Laneforge.Core.Store.Sqlite;
using Microsoft.Extensions.Options;
using SQLite.Framework;

namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class LaneforgeDatabaseTests
{
    [Fact]
    public void Open_Should_CreateFolderAndSetLatestVersion_When_DatabaseDoesNotExist()
    {
        using var database = StoreTestDatabase.Create();

        var version = database.Database.Pragmas.UserVersion;

        File.Exists(database.DatabasePath).Should().BeTrue();
        version.Should().Be(10);
        LaneforgeSchema.LatestVersion.Should().Be(10);
    }

    [Fact]
    public void Open_Should_UseWalForeignKeysAndBusyTimeout_When_Opened()
    {
        using var database = StoreTestDatabase.Create();

        var pragmas = database.Database.Pragmas;

        pragmas.JournalMode.ToString().Should().BeEquivalentTo("wal");
        pragmas.ForeignKeys.Should().BeTrue();
        pragmas.BusyTimeout.Should().Be(30_000);
    }

    [Fact]
    public async Task Open_Should_KeepDataAndVersion_When_OpenedAgain()
    {
        using var database = StoreTestDatabase.Create();
        var repository = StoreTestDatabase.NewRepository("/repos/a");
        database.Repositories.Add(repository);
        await database.SaveChangesAsync(CancellationToken.None);

        using var reopened = StoreTestDatabase.Reopen(database.DatabasePath);

        reopened.Database.Pragmas.UserVersion.Should().Be(LaneforgeSchema.LatestVersion);
        (await reopened.Repositories.FindAsync(repository.Id, CancellationToken.None)).Should().Be(repository);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(11)]
    public void Open_Should_RejectNoncanonicalVersion(int version)
    {
        using var database = StoreTestDatabase.Create();
        Seed(database.DatabasePath, raw => raw.Pragmas.UserVersion = version);

        var open = () => database.Database;

        open.Should().Throw<InvalidOperationException>()
            .WithMessage($"*{version}*{LaneforgeSchema.LatestVersion}*");
    }

    [Fact]
    public void Open_Should_RejectUnversionedNonemptyDatabase()
    {
        using var database = StoreTestDatabase.Create();
        Seed(database.DatabasePath, raw => raw.Execute("CREATE TABLE legacy (id INTEGER NOT NULL PRIMARY KEY);"));

        var open = () => database.Database;

        open.Should().Throw<InvalidOperationException>()
            .WithMessage($"*0*{LaneforgeSchema.LatestVersion}*");
    }

    [Fact]
    public void Constructor_Should_LeaveSchemaUntouched_When_NotInitialized()
    {
        var root = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        try
        {
            using var database = new LaneforgeDatabase(CreateOptions(Path.Combine(root, "laneforge.db")));

            database.Pragmas.UserVersion.Should().Be(0);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Initialize_Should_ApplySchemaOnlyOnce_When_CalledAgain()
    {
        using var database = StoreTestDatabase.Create();
        var initializer = new DatabaseInitializer(CreateOptions(database.DatabasePath));
        initializer.Initialize();
        Seed(database.DatabasePath, raw => raw.Pragmas.UserVersion = 1);

        var again = () => initializer.Initialize();

        again.Should().NotThrow();
    }

    private static LaneforgeDatabaseOptions CreateOptions(string databasePath) =>
        new(Options.Create(new StoreOptions { DatabasePath = databasePath }));

    private static void Seed(string databasePath, Action<SQLiteDatabase> seed)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        using var raw = new SQLiteDatabase(new SQLiteOptionsBuilder(databasePath).Build());
        seed(raw);
    }
}
