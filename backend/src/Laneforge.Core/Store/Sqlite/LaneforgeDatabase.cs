using SQLite.Framework.Exceptions;

namespace Laneforge.Core.Store.Sqlite;

[ScopedService(typeof(ILaneforgeDatabase))]
internal sealed class LaneforgeDatabase(LaneforgeConnectionPool pool) : ILaneforgeDatabase, IDisposable
{
    private readonly StoreChangeTracker _changes = new();
    private readonly Lock _lock = new();
    private LaneforgeStoreSets? _sets;
    private bool _disposed;

    public LaneforgeConnection Connection => Sets.Connection;

    public IStoreSet<Installation> Installation => Sets.Installation;

    public IStoreSet<StoredRepository> Repositories => Sets.Repositories;

    public IStoreSet<StoredLane> Lanes => Sets.Lanes;

    public IStoreSet<AgentSession> AgentSessions => Sets.AgentSessions;

    public IStoreSet<AgentEventRecord> AgentEvents => Sets.AgentEvents;

    public IStoreSet<ObservedLogCursor> ObservedLogCursors => Sets.ObservedLogCursors;

    public IStoreSet<Setting> Settings => Sets.Settings;

    public IStoreSet<ResolvedPendingInput> ResolvedPendingInputs => Sets.ResolvedPendingInputs;

    private LaneforgeStoreSets Sets
    {
        get
        {
            lock (_lock)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                return _sets ??= new LaneforgeStoreSets(pool.Rent(), _changes);
            }
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var changes = _changes.Take();
        if (changes.Count == 0)
        {
            return Task.CompletedTask;
        }

        var connection = Connection;
        try
        {
            using var transaction = connection.BeginTransaction();
            foreach (var change in changes)
            {
                change();
            }

            transaction.Commit();
        }
        catch (SQLiteException exception)
        {
            throw StoreErrors.Translate(exception);
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        LaneforgeStoreSets? sets;
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            sets = _sets;
            _sets = null;
        }

        if (sets is not null)
        {
            pool.Return(sets.Connection);
        }
    }
}
