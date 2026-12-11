namespace Laneforge.Core.Abstraction.Store;

internal interface ILaneforgeDatabase
{
    IStoreSet<Installation> Installation { get; }

    IStoreSet<StoredRepository> Repositories { get; }

    IStoreSet<StoredLane> Lanes { get; }

    IStoreSet<AgentSession> AgentSessions { get; }

    IStoreSet<AgentEventRecord> AgentEvents { get; }

    IStoreSet<ObservedLogCursor> ObservedLogCursors { get; }

    IStoreSet<Setting> Settings { get; }

    IStoreSet<ResolvedPendingInput> ResolvedPendingInputs { get; }

    IStoreSet<UsageLimitSnapshot> UsageLimitSnapshots { get; }

    IStoreSet<SessionMediaRecord> SessionMedia { get; }
    IStoreSet<LaneDeletion> LaneDeletions { get; }

    IStoreSet<DeletedSession> DeletedSessions { get; }

    IStoreSet<DeletedSessionCost> DeletedSessionCosts { get; }

    IStoreSet<DeletedUsageEvent> DeletedUsageEvents { get; }

    IStoreSet<LiveMessage> LiveMessages { get; }

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
