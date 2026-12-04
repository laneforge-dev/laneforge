namespace Laneforge.Core.Abstraction.Store;

internal interface ILaneforgeDatabase
{
    IStoreSet<Installation> Installation { get; }

    IStoreSet<StoredRepository> Repositories { get; }

    IStoreSet<StoredLane> Lanes { get; }

    IAgentSessionSet AgentSessions { get; }

    IStoreSet<AgentEventRecord> AgentEvents { get; }

    IStoreSet<ObservedLogCursor> ObservedLogCursors { get; }

    IStoreSet<Setting> Settings { get; }

    IStoreSet<ResolvedPendingInput> ResolvedPendingInputs { get; }

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
