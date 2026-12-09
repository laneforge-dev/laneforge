using Laneforge.Core.Events;
using Laneforge.Core.Store.Options;
using Laneforge.Core.Store.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SQLite.Framework;

namespace Laneforge.Core.UnitTests.Infrastructure;

internal sealed class SqliteTestDatabase : IDisposable
{
    private readonly string _rootPath;
    private readonly LaneforgeConnectionPool _pool;
    private readonly DatabaseInitializer _initializer;
    private readonly List<LaneforgeDatabase> _databases = [];
    private readonly Lock _lock = new();

    private SqliteTestDatabase(string rootPath, string databasePath)
    {
        _rootPath = rootPath;
        DatabasePath = databasePath;
        _pool = new LaneforgeConnectionPool(new LaneforgeDatabaseOptions(Options.Create(new StoreOptions { DatabasePath = databasePath })));
        _initializer = new DatabaseInitializer(_pool);
    }

    public string DatabasePath { get; }

    public LaneforgeConnectionPool Pool => _pool;

    public static SqliteTestDatabase Create()
    {
        var rootPath = NewRootPath();
        return new SqliteTestDatabase(rootPath, Path.Combine(rootPath, "nested", "laneforge.db"));
    }

    public static SqliteTestDatabase FromFixture(string fixtureName)
    {
        var rootPath = NewRootPath();
        var databasePath = Path.Combine(rootPath, "laneforge.db");
        Directory.CreateDirectory(rootPath);
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName), databasePath);
        return new SqliteTestDatabase(rootPath, databasePath);
    }

    public void Initialize() => _initializer.Initialize();

    public LaneforgeDatabase CreateDatabase() =>
        CreateDatabase(new ServiceCollection().BuildServiceProvider(), NullLogger<EventDispatcher>.Instance, new EventCollection());

    public LaneforgeDatabase CreateDatabase(IServiceProvider services, ILogger<EventDispatcher> logger, EventCollection events)
    {
        var database = new LaneforgeDatabase(_pool, events, new EventDispatcher(services, logger));
        lock (_lock)
        {
            _databases.Add(database);
        }

        return database;
    }

    public void Seed(Action<SQLiteDatabase> seed)
    {
        using var raw = new SQLiteDatabase(new SQLiteOptionsBuilder(DatabasePath).Build());
        seed(raw);
    }

    public void Dispose()
    {
        lock (_lock)
        {
            foreach (var database in _databases)
            {
                database.Dispose();
            }

            _databases.Clear();
        }

        _pool.Dispose();
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, recursive: true);
        }
    }

    private static string NewRootPath() => Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
}
