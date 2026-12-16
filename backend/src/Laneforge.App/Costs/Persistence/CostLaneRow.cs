using Laneforge.App.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Costs.Persistence;

internal sealed class CostLaneRow
{
    public Guid LaneId { get; set; }

    public Guid RepositoryId { get; set; }

    public string RepositoryPath { get; set; } = "";

    public string BaseBranch { get; set; } = "";

    public LaneKind Kind { get; set; }

    public string? Branch { get; set; }

    public string? ForkCommit { get; set; }

    public string? LastHeadCommit { get; set; }

    public DateTimeOffset? MergedAt { get; set; }

    public LaneStatus Status { get; set; }

    public string Name { get; set; } = "";

    public static CostLaneRow Read(ref StoreRowReader row) => new()
    {
        LaneId = row.Get<Guid>(0),
        RepositoryId = row.Get<Guid>(1),
        RepositoryPath = row.Get<string>(2),
        BaseBranch = row.Get<string>(3),
        Kind = LaneKindText.Parse(row.Get<string>(4)),
        Branch = row.GetString(5),
        ForkCommit = row.GetString(6),
        LastHeadCommit = row.GetString(7),
        MergedAt = row.GetNullable<DateTimeOffset>(8),
        Status = LaneStatusText.Parse(row.Get<string>(9)),
        Name = row.Get<string>(10)
    };
}
