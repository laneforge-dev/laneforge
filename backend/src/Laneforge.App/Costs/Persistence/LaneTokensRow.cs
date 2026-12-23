using Laneforge.App.Persistence;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Costs.Persistence;

internal sealed class LaneTokensRow
{
    public Guid LaneId { get; set; }

    public Guid RepositoryId { get; set; }

    public string RepositoryName { get; set; } = "";

    public string LaneName { get; set; } = "";

    public string? Branch { get; set; }

    public LaneKind Kind { get; set; }

    public bool Removed { get; set; }

    public string AgentId { get; set; } = "";

    public long Tokens { get; set; }

    public double? CostUsd { get; set; }

    public bool CostEstimated { get; set; }

    public static LaneTokensRow Read(ref StoreRowReader row) => new()
    {
        LaneId = row.Get<Guid>(0),
        RepositoryId = row.Get<Guid>(1),
        RepositoryName = row.Get<string>(2),
        LaneName = row.Get<string>(3),
        Branch = row.GetString(4),
        Kind = LaneKindText.Parse(row.Get<string>(5)),
        Removed = row.Get<bool>(6),
        AgentId = row.Get<string>(7),
        Tokens = row.Get<long>(8),
        CostUsd = row.GetNullable<double>(9),
        CostEstimated = row.Get<bool>(10)
    };
}
