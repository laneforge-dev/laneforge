using Laneforge.Contracts.Workspaces.Models;
using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Workspaces.Lanes.Models;

[StoreTable("lane_deletions")]
internal sealed class LaneDeletionRecord
{
    public Guid Id { get; set; }

    [StoreForeignKey(typeof(RepositoryRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex]
    public Guid RepositoryId { get; set; }

    [StoreForeignKey(typeof(LaneRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex(IsUnique = true)]
    public Guid LaneId { get; set; }

    public LaneDeletionMode Mode { get; set; }

    [StoreIndex]
    public LaneDeletionStatus Status { get; set; }

    public bool RemoveWorktree { get; set; }

    public bool RemoveAgentFiles { get; set; }

    public DateTimeOffset RequestedAt { get; set; }

    public DateTimeOffset? DecidedAt { get; set; }

    public int Attempts { get; set; }

    public string? LastError { get; set; }
}
