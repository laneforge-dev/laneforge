using Laneforge.Core.Events;
using Laneforge.Core.Store.Sqlite;
using Microsoft.Extensions.Logging;
using SQLite.Framework.Extensions;

namespace Laneforge.Core.UnitTests.Infrastructure;

public abstract class StoreTestingBase : IDisposable
{
    private protected StoreTestingBase(SqliteTestDatabase testDatabase)
    {
        TestDatabase = testDatabase;
    }

    protected StoreTestingBase()
        : this(SqliteTestDatabase.Create())
    {
    }

    protected static CancellationToken CurrentCancellationToken => TestContext.Current.CancellationToken;

    private protected SqliteTestDatabase TestDatabase { get; }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            TestDatabase.Dispose();
        }
    }

    private protected LaneforgeDatabase CreateDatabase()
    {
        TestDatabase.Initialize();
        return TestDatabase.CreateDatabase();
    }

    private protected LaneforgeDatabase CreateDatabase(IServiceProvider services, ILogger<EventDispatcher> logger, EventCollection events)
    {
        TestDatabase.Initialize();
        return TestDatabase.CreateDatabase(services, logger, events);
    }

    private protected async Task<int> CountRowsAsync(string table)
    {
        using var database = CreateDatabase();
        return await database.Connection.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {table};", [], CurrentCancellationToken);
    }

    private protected async Task SaveAsync(Action<LaneforgeDatabase> change)
    {
        using var database = CreateDatabase();
        change(database);
        await database.SaveChangesAsync(CurrentCancellationToken);
    }

    private protected async Task<TEntity> AddAsync<TEntity>(Func<LaneforgeDatabase, IStoreSet<TEntity>> set, TEntity entity)
        where TEntity : class
    {
        await SaveAsync(database => set(database).Add(entity));
        return entity;
    }

    private protected Task<StoredRepository> AddRepositoryAsync(string path = "/repos/app", string name = "repo", int minutes = 0) =>
        AddAsync(database => database.Repositories, StoreFactory.NewRepository(path, name, minutes));

    private protected Task<StoredLane> AddLaneAsync(Guid repositoryId, string name, int minutes = 0) =>
        AddAsync(database => database.Lanes, StoreFactory.NewLane(repositoryId, name, minutes));

    private protected Task<AgentSession> AddSessionAsync(
        Guid? repositoryId = null,
        Guid? laneId = null,
        string? externalSessionId = null,
        int minutes = 0) =>
        AddAsync(database => database.AgentSessions, StoreFactory.NewSession(repositoryId, laneId, externalSessionId, minutes));
}
