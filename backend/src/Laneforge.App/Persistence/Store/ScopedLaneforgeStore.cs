using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments.Models;
using Laneforge.App.Costs.Models;
using Laneforge.App.Costs.UsageLimits.Models;
using Laneforge.App.Live.Models;
using Laneforge.App.Media.Models;
using Laneforge.App.Persistence.Connections;
using Laneforge.App.Persistence.Models;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.PendingInputs.Models;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Persistence.Store;

[ScopedService(typeof(ILaneforgeStore))]
internal sealed class ScopedLaneforgeStore(LaneforgeConnectionPool pool) : ILaneforgeStore, IDisposable
{
    private LaneforgeStore? _store;
    private bool _disposed;

    private LaneforgeStore Store
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _store ??= new LaneforgeStore(pool.Rent(), new StoreChanges(readOnly: true));
        }
    }

    public IStoreSet<InstallationRecord> Installation => Store.Installation;

    public IStoreSet<RepositoryRecord> Repositories => Store.Repositories;

    public IStoreSet<RepositoryTaskPrefixRecord> RepositoryTaskPrefixes => Store.RepositoryTaskPrefixes;

    public IStoreSet<RetiredTaskPrefixRecord> RetiredTaskPrefixes => Store.RetiredTaskPrefixes;

    public IStoreSet<LaneRecord> Lanes => Store.Lanes;

    public IStoreSet<LaneDeletionRecord> LaneDeletions => Store.LaneDeletions;

    public IStoreSet<AgentSessionRecord> AgentSessions => Store.AgentSessions;

    public IStoreSet<AgentEventRecord> AgentEvents => Store.AgentEvents;

    public IStoreSet<ObservedCursorRecord> ObservedCursors => Store.ObservedCursors;

    public IStoreSet<ResolvedPendingInputRecord> ResolvedPendingInputs => Store.ResolvedPendingInputs;

    public IStoreSet<UsageLimitSnapshotRecord> UsageLimitSnapshots => Store.UsageLimitSnapshots;

    public IStoreSet<CostRecord> CostRecords => Store.CostRecords;

    public IStoreSet<AttachmentRecord> Attachments => Store.Attachments;

    public IStoreSet<SessionAttachmentRecord> SessionAttachments => Store.SessionAttachments;

    public IStoreSet<TaskAttachmentRecord> TaskAttachments => Store.TaskAttachments;

    public IStoreSet<SessionMediaRecord> SessionMedia => Store.SessionMedia;

    public IStoreSet<LiveMessageRecord> LiveMessages => Store.LiveMessages;

    public IStoreSet<TaskItemRecord> Tasks => Store.Tasks;

    public IStoreSet<TaskLabelRecord> TaskLabels => Store.TaskLabels;

    public IStoreSet<TaskLabelAssignmentRecord> TaskLabelAssignments => Store.TaskLabelAssignments;

    public IStoreSet<TaskLaneRecord> TaskLanes => Store.TaskLanes;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_store is not null)
        {
            pool.Return(_store.Connection);
            _store = null;
        }
    }
}
