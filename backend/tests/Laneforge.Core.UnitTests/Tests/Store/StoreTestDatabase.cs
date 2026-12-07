using Laneforge.Core.Store.Options;
using Laneforge.Core.Store.Sqlite;
using Microsoft.Extensions.Options;
using SQLite.Framework.Extensions;

namespace Laneforge.Core.UnitTests.Tests.Store;

internal sealed class StoreTestDatabase : IDisposable
{
    private static readonly DateTimeOffset BaseTime = new(2026, 11, 22, 10, 0, 0, TimeSpan.Zero);

    private readonly string _rootPath;
    private readonly bool _ownsRoot;
    private readonly Lazy<LaneforgeDatabase> _database;

    private StoreTestDatabase(string rootPath, string databasePath, bool ownsRoot = true)
    {
        _rootPath = rootPath;
        _ownsRoot = ownsRoot;
        DatabasePath = databasePath;
        _database = new Lazy<LaneforgeDatabase>(() => Open(databasePath), LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public string DatabasePath { get; }

    public LaneforgeDatabase Database => _database.Value;

    public IStoreSet<StoredRepository> Repositories => Database.Repositories;

    public IStoreSet<StoredLane> Lanes => Database.Lanes;

    public IStoreSet<AgentSession> Sessions => Database.AgentSessions;

    public IStoreSet<AgentEventRecord> Events => Database.AgentEvents;

    public IStoreSet<ObservedLogCursor> Cursors => Database.ObservedLogCursors;

    public IStoreSet<Setting> Settings => Database.Settings;

    public IStoreSet<Installation> Installation => Database.Installation;

    public IStoreSet<ResolvedPendingInput> ResolvedPendingInputs => Database.ResolvedPendingInputs;

    public static StoreTestDatabase Create()
    {
        var rootPath = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        return new StoreTestDatabase(rootPath, Path.Combine(rootPath, "nested", "laneforge.db"));
    }

    public static StoreTestDatabase CreateFromFixture(string fixtureName)
    {
        var rootPath = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        var databasePath = Path.Combine(rootPath, "laneforge.db");
        Directory.CreateDirectory(rootPath);
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName), databasePath);
        return new StoreTestDatabase(rootPath, databasePath);
    }

    public static StoreTestDatabase Reopen(string databasePath) =>
        new(Path.GetDirectoryName(databasePath)!, databasePath, ownsRoot: false);

    public static LaneforgeDatabase Open(string databasePath)
    {
        var options = new LaneforgeDatabaseOptions(Options.Create(new StoreOptions { DatabasePath = databasePath }));
        new DatabaseInitializer(options).Initialize();
        return new LaneforgeDatabase(options);
    }

    public static DateTimeOffset At(int minutes) => BaseTime.AddMinutes(minutes);

    public static StoredRepository NewRepository(string path, string name = "repo", int minutes = 0) =>
        new(Guid.NewGuid(), path, name, "main", At(minutes));

    public static StoredLane NewLane(Guid repositoryId, string name, int minutes = 0) =>
        new(Guid.NewGuid(), repositoryId, name, $"lane/{name}", $"/tmp/worktrees/{name}", At(minutes));

    public static AgentSession NewSession(
        Guid? repositoryId = null,
        Guid? laneId = null,
        string? externalSessionId = null,
        int minutes = 0) =>
        new(
            Guid.NewGuid(),
            AgentSessionKind.Managed,
            AgentVendor.ClaudeCode,
            repositoryId,
            laneId,
            externalSessionId,
            "/tmp/cwd",
            null,
            AgentSessionStatus.Starting,
            null,
            null,
            At(minutes),
            At(minutes));

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        Database.SaveChangesAsync(cancellationToken);

    public Task<int> ExecuteScalarAsync(string sql) =>
        Database.ExecuteScalarAsync<int>(sql, [], CancellationToken.None);

    public Task<int> ExecuteAsync(string sql) =>
        Database.ExecuteAsync(sql, [], CancellationToken.None);

    public void Dispose()
    {
        if (_database.IsValueCreated)
        {
            _database.Value.Dispose();
        }

        if (_ownsRoot && Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, recursive: true);
        }
    }
}
