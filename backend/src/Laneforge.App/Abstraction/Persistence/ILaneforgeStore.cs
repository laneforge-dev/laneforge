using Laneforge.App.Attachments.Models;
using Laneforge.App.Costs.Models;
using Laneforge.App.Costs.UsageLimits.Models;
using Laneforge.App.Live.Models;
using Laneforge.App.Media.Models;
using Laneforge.App.Persistence.Models;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.PendingInputs.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Abstraction.Persistence;

internal interface ILaneforgeStore
{
    IStoreSet<InstallationRecord> Installation { get; }

    IStoreSet<RepositoryRecord> Repositories { get; }

    IStoreSet<LaneRecord> Lanes { get; }

    IStoreSet<LaneDeletionRecord> LaneDeletions { get; }

    IStoreSet<AgentSessionRecord> AgentSessions { get; }

    IStoreSet<AgentEventRecord> AgentEvents { get; }

    IStoreSet<ObservedCursorRecord> ObservedCursors { get; }

    IStoreSet<ResolvedPendingInputRecord> ResolvedPendingInputs { get; }

    IStoreSet<UsageLimitSnapshotRecord> UsageLimitSnapshots { get; }

    IStoreSet<CostRecord> CostRecords { get; }

    IStoreSet<AttachmentRecord> Attachments { get; }

    IStoreSet<SessionMediaRecord> SessionMedia { get; }

    IStoreSet<LiveMessageRecord> LiveMessages { get; }
}
