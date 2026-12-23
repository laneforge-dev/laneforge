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

internal sealed class LaneforgeStore(LaneforgeConnection connection, StoreChanges changes) : ILaneforgeStore
{
    private StoreSet<InstallationRecord>? _installation;
    private StoreSet<RepositoryRecord>? _repositories;
    private StoreSet<RepositoryTaskPrefixRecord>? _repositoryTaskPrefixes;
    private StoreSet<RetiredTaskPrefixRecord>? _retiredTaskPrefixes;
    private StoreSet<LaneRecord>? _lanes;
    private StoreSet<LaneDeletionRecord>? _laneDeletions;
    private StoreSet<AgentSessionRecord>? _agentSessions;
    private AgentEventSet? _agentEvents;
    private StoreSet<ObservedCursorRecord>? _observedCursors;
    private StoreSet<ResolvedPendingInputRecord>? _resolvedPendingInputs;
    private StoreSet<UsageLimitSnapshotRecord>? _usageLimitSnapshots;
    private StoreSet<CostRecord>? _costRecords;
    private StoreSet<AttachmentRecord>? _attachments;
    private StoreSet<SessionAttachmentRecord>? _sessionAttachments;
    private StoreSet<TaskAttachmentRecord>? _taskAttachments;
    private StoreSet<SessionMediaRecord>? _sessionMedia;
    private StoreSet<LiveMessageRecord>? _liveMessages;
    private StoreSet<TaskItemRecord>? _tasks;
    private StoreSet<TaskLabelRecord>? _taskLabels;
    private StoreSet<TaskLabelAssignmentRecord>? _taskLabelAssignments;
    private StoreSet<TaskLaneRecord>? _taskLanes;

    public LaneforgeConnection Connection { get; } = connection;

    public IStoreSet<InstallationRecord> Installation => _installation ??= new(Connection.Table<InstallationRecord>(), changes);

    public IStoreSet<RepositoryRecord> Repositories => _repositories ??= new(Connection.Table<RepositoryRecord>(), changes);

    public IStoreSet<RepositoryTaskPrefixRecord> RepositoryTaskPrefixes => _repositoryTaskPrefixes ??= new(Connection.Table<RepositoryTaskPrefixRecord>(), changes);

    public IStoreSet<RetiredTaskPrefixRecord> RetiredTaskPrefixes => _retiredTaskPrefixes ??= new(Connection.Table<RetiredTaskPrefixRecord>(), changes);

    public IStoreSet<LaneRecord> Lanes => _lanes ??= new(Connection.Table<LaneRecord>(), changes);

    public IStoreSet<LaneDeletionRecord> LaneDeletions => _laneDeletions ??= new(Connection.Table<LaneDeletionRecord>(), changes);

    public IStoreSet<AgentSessionRecord> AgentSessions => _agentSessions ??= new(Connection.Table<AgentSessionRecord>(), changes);

    public IStoreSet<AgentEventRecord> AgentEvents => _agentEvents ??= new(Connection, Connection.Table<AgentEventRecord>(), changes);

    public IStoreSet<ObservedCursorRecord> ObservedCursors => _observedCursors ??= new(Connection.Table<ObservedCursorRecord>(), changes);

    public IStoreSet<ResolvedPendingInputRecord> ResolvedPendingInputs => _resolvedPendingInputs ??= new(Connection.Table<ResolvedPendingInputRecord>(), changes);

    public IStoreSet<UsageLimitSnapshotRecord> UsageLimitSnapshots => _usageLimitSnapshots ??= new(Connection.Table<UsageLimitSnapshotRecord>(), changes);

    public IStoreSet<CostRecord> CostRecords => _costRecords ??= new(Connection.Table<CostRecord>(), changes);

    public IStoreSet<AttachmentRecord> Attachments => _attachments ??= new(Connection.Table<AttachmentRecord>(), changes);

    public IStoreSet<SessionAttachmentRecord> SessionAttachments => _sessionAttachments ??= new(Connection.Table<SessionAttachmentRecord>(), changes);

    public IStoreSet<TaskAttachmentRecord> TaskAttachments => _taskAttachments ??= new(Connection.Table<TaskAttachmentRecord>(), changes);

    public IStoreSet<SessionMediaRecord> SessionMedia => _sessionMedia ??= new(Connection.Table<SessionMediaRecord>(), changes);

    public IStoreSet<LiveMessageRecord> LiveMessages => _liveMessages ??= new(Connection.Table<LiveMessageRecord>(), changes);

    public IStoreSet<TaskItemRecord> Tasks => _tasks ??= new(Connection.Table<TaskItemRecord>(), changes);

    public IStoreSet<TaskLabelRecord> TaskLabels => _taskLabels ??= new(Connection.Table<TaskLabelRecord>(), changes);

    public IStoreSet<TaskLabelAssignmentRecord> TaskLabelAssignments => _taskLabelAssignments ??= new(Connection.Table<TaskLabelAssignmentRecord>(), changes);

    public IStoreSet<TaskLaneRecord> TaskLanes => _taskLanes ??= new(Connection.Table<TaskLaneRecord>(), changes);
}
