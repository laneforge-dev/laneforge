using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Workspaces.Lanes.Models;

[StoreTable("lanes")]
[StoreForeignKey(nameof(RepositoryId), typeof(RepositoryRecord), OnDelete = StoreDelete.Restrict)]
[StoreIndex(nameof(RepositoryId), nameof(Status))]
[StoreIndex(nameof(RepositoryId), nameof(Name), IsUnique = true, Filter = "status <> 'deleted'")]
[StoreIndex(nameof(RepositoryId), IsUnique = true, Filter = "kind = 'main'", Name = "ux_lanes_main")]
internal sealed class LaneRecord
{
    [StoreKey]
    public Guid Id { get; set; }

    public Guid RepositoryId { get; set; }

    public LaneKind Kind { get; set; }

    public LaneStatus Status { get; set; }

    public string Name { get; set; } = "";

    public string? Branch { get; set; }

    public string? WorktreePath { get; set; }

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }

    public string? ForkCommit { get; set; }

    public string? LastHeadCommit { get; set; }

    public DateTimeOffset? MergedAt { get; set => field = value?.ToUniversalTime(); }

    public DateTimeOffset? ArchivedAt { get; set => field = value?.ToUniversalTime(); }

    public DateTimeOffset? DeletedAt { get; set => field = value?.ToUniversalTime(); }
}
