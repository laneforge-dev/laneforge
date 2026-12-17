using Laneforge.Contracts.Workspaces.Models;
using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Workspaces.Lanes.Models;

[StoreTable("lane_deletions")]
[StoreForeignKey(nameof(RepositoryId), typeof(RepositoryRecord), OnDelete = StoreDelete.Cascade)]
[StoreForeignKey(nameof(LaneId), typeof(LaneRecord), OnDelete = StoreDelete.Cascade)]
[StoreIndex(nameof(LaneId), IsUnique = true)]
[StoreIndex(nameof(Status))]
internal sealed class LaneDeletionRecord
{
    [StoreKey]
    public Guid Id { get; set; }

    public Guid RepositoryId { get; set; }

    public Guid LaneId { get; set; }

    public LaneDeletionMode Mode { get; set; }

    public LaneDeletionStatus Status { get; set; }

    public bool RemoveWorktree { get; set; }

    public bool RemoveAgentFiles { get; set; }

    public DateTimeOffset RequestedAt { get; set => field = value.ToUniversalTime(); }

    public DateTimeOffset? DecidedAt { get; set => field = value?.ToUniversalTime(); }

    public int Attempts { get; set; }

    public string? LastError { get; set; }
}
