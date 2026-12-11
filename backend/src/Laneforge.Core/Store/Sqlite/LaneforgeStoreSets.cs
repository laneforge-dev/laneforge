using Laneforge.Core.Store.Sqlite.Sets;

namespace Laneforge.Core.Store.Sqlite;

internal sealed class LaneforgeStoreSets(LaneforgeConnection connection, StoreChangeTracker changes)
{
    public LaneforgeConnection Connection { get; } = connection;

    public IStoreSet<Installation> Installation { get; } = new StoreSet<Installation>(connection.Table<Installation>(), changes);

    public IStoreSet<StoredRepository> Repositories { get; } = new StoreSet<StoredRepository>(connection.Table<StoredRepository>(), changes);

    public IStoreSet<StoredLane> Lanes { get; } = new StoreSet<StoredLane>(connection.Table<StoredLane>(), changes);

    public IStoreSet<AgentSession> AgentSessions { get; } = new StoreSet<AgentSession>(connection.Table<AgentSession>(), changes);

    public IStoreSet<AgentEventRecord> AgentEvents { get; } = new AgentEventSet(connection, connection.Table<AgentEventRecord>(), changes);

    public IStoreSet<ObservedLogCursor> ObservedLogCursors { get; } =
        new StoreSet<ObservedLogCursor>(connection.Table<ObservedLogCursor>(), changes);

    public IStoreSet<Setting> Settings { get; } = new StoreSet<Setting>(connection.Table<Setting>(), changes);

    public IStoreSet<ResolvedPendingInput> ResolvedPendingInputs { get; } =
        new StoreSet<ResolvedPendingInput>(connection.Table<ResolvedPendingInput>(), changes);

    public IStoreSet<UsageLimitSnapshot> UsageLimitSnapshots { get; } =
        new StoreSet<UsageLimitSnapshot>(connection.Table<UsageLimitSnapshot>(), changes);

    public IStoreSet<SessionMediaRecord> SessionMedia { get; } =
        new StoreSet<SessionMediaRecord>(connection.Table<SessionMediaRecord>(), changes);

    public IStoreSet<LaneDeletion> LaneDeletions { get; } = new StoreSet<LaneDeletion>(connection.Table<LaneDeletion>(), changes);

    public IStoreSet<DeletedSession> DeletedSessions { get; } =
        new StoreSet<DeletedSession>(connection.Table<DeletedSession>(), changes);

    public IStoreSet<DeletedSessionCost> DeletedSessionCosts { get; } =
        new StoreSet<DeletedSessionCost>(connection.Table<DeletedSessionCost>(), changes);

    public IStoreSet<DeletedUsageEvent> DeletedUsageEvents { get; } =
        new StoreSet<DeletedUsageEvent>(connection.Table<DeletedUsageEvent>(), changes);

    public IStoreSet<LiveMessage> LiveMessages { get; } =
        new StoreSet<LiveMessage>(connection.Table<LiveMessage>(), changes);
}
