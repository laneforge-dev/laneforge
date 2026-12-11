using Laneforge.Core.Events;
using SQLite.Framework.Exceptions;

namespace Laneforge.Core.Store.Sqlite;

[ScopedService(typeof(ILaneforgeDatabase))]
internal sealed class LaneforgeDatabase(LaneforgeConnectionPool pool, EventCollection events, EventDispatcher dispatcher) : ILaneforgeDatabase, IDisposable
{
    private readonly StoreChangeTracker _changes = new();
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

    public IStoreSet<UsageLimitSnapshot> UsageLimitSnapshots => Sets.UsageLimitSnapshots;

    public IStoreSet<SessionMediaRecord> SessionMedia => Sets.SessionMedia;
    public IStoreSet<LaneDeletion> LaneDeletions => Sets.LaneDeletions;

    public IStoreSet<DeletedSession> DeletedSessions => Sets.DeletedSessions;

    public IStoreSet<DeletedSessionCost> DeletedSessionCosts => Sets.DeletedSessionCosts;

    public IStoreSet<DeletedUsageEvent> DeletedUsageEvents => Sets.DeletedUsageEvents;

    public IStoreSet<LiveMessage> LiveMessages => Sets.LiveMessages;

    private LaneforgeStoreSets Sets
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _sets ??= new LaneforgeStoreSets(pool.Rent(), _changes);
        }
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var changes = _changes.Take();
        try
        {
            Commit(changes);
        }
        catch
        {
            events.Pop();
            throw;
        }

        await dispatcher.DispatchAsync(events.Pop(), cancellationToken);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_sets is not null)
        {
            pool.Return(_sets.Connection);
            _sets = null;
        }
    }

    private void Commit(IReadOnlyList<Action> changes)
    {
        if (changes.Count == 0)
        {
            return;
        }

        var connection = Connection;
        try
        {
            using var transaction = connection.BeginTransaction();
            connection.Execute("PRAGMA defer_foreign_keys = ON;");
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
    }
}
