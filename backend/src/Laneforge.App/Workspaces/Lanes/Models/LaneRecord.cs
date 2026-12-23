using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Workspaces.Lanes.Models;

[StoreTable("lanes")]
internal sealed class LaneRecord
{
    public Guid Id { get; set; }

    [StoreForeignKey(typeof(RepositoryRecord), OnDelete = StoreDelete.Restrict)]
    [StoreIndex(With = [nameof(Status)])]
    [StoreIndex(With = [nameof(Branch)], IsUnique = true, Filter = "{Status} <> {LaneStatus.Deleted}")]
    [StoreIndex(IsUnique = true, Filter = "{Kind} = 'main'", Name = "ux_lanes_main")]
    public Guid RepositoryId { get; set; }

    public LaneKind Kind { get; set; }

    public LaneStatus Status { get; set; }

    public string Name { get; set; } = "";

    public string? Branch { get; set; }

    public string? WorktreePath { get; set; }

    public string? BaseBranch { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public string? ForkCommit { get; set; }

    public string? LastHeadCommit { get; set; }

    public DateTimeOffset? MergedAt { get; set; }

    public DateTimeOffset? ArchivedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
}
