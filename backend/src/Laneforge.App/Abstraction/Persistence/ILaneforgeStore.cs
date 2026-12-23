using Laneforge.App.Attachments.Models;
using Laneforge.App.Costs.Models;
using Laneforge.App.Costs.UsageLimits.Models;
using Laneforge.App.Live.Models;
using Laneforge.App.Media.Models;
using Laneforge.App.Persistence.Models;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.PendingInputs.Models;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Abstraction.Persistence;

internal interface ILaneforgeStore
{
    IStoreSet<InstallationRecord> Installation { get; }

    IStoreSet<RepositoryRecord> Repositories { get; }

    IStoreSet<RepositoryTaskPrefixRecord> RepositoryTaskPrefixes { get; }

    IStoreSet<RetiredTaskPrefixRecord> RetiredTaskPrefixes { get; }

    IStoreSet<LaneRecord> Lanes { get; }

    IStoreSet<LaneDeletionRecord> LaneDeletions { get; }

    IStoreSet<AgentSessionRecord> AgentSessions { get; }

    IStoreSet<AgentEventRecord> AgentEvents { get; }

    IStoreSet<ObservedCursorRecord> ObservedCursors { get; }

    IStoreSet<ResolvedPendingInputRecord> ResolvedPendingInputs { get; }

    IStoreSet<UsageLimitSnapshotRecord> UsageLimitSnapshots { get; }

    IStoreSet<CostRecord> CostRecords { get; }

    IStoreSet<AttachmentRecord> Attachments { get; }

    IStoreSet<SessionAttachmentRecord> SessionAttachments { get; }

    IStoreSet<TaskAttachmentRecord> TaskAttachments { get; }

    IStoreSet<SessionMediaRecord> SessionMedia { get; }

    IStoreSet<LiveMessageRecord> LiveMessages { get; }

    IStoreSet<TaskItemRecord> Tasks { get; }

    IStoreSet<TaskLabelRecord> TaskLabels { get; }

    IStoreSet<TaskLabelAssignmentRecord> TaskLabelAssignments { get; }

    IStoreSet<TaskLaneRecord> TaskLanes { get; }
}
