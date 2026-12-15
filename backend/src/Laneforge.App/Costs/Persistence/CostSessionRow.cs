using Laneforge.Agents.Models.Identity;
using Laneforge.App.Persistence;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Costs.Persistence;

internal sealed class CostSessionRow
{
    public Guid SessionId { get; set; }

    public string? Title { get; set; }

    public AgentId AgentId { get; set; }

    public Guid RepositoryId { get; set; }

    public Guid LaneId { get; set; }

    public AgentSessionKindContract Kind { get; set; }

    public AgentSessionStatusContract Status { get; set; }

    public string Cwd { get; set; } = "";

    public DateTimeOffset? DeletedAt { get; set; }

    public bool ConciseResponses { get; set; }

    public bool CompactCommandOutput { get; set; }

    public double CostUsd { get; set; }

    public double EstimatedUsd { get; set; }

    public long Tokens { get; set; }

    public long LastSequence { get; set; }

    public static CostSessionRow Read(ref StoreRowReader row) => new()
    {
        SessionId = row.Get<Guid>(0),
        Title = row.GetString(1),
        AgentId = new AgentId(row.Get<string>(2)),
        RepositoryId = row.Get<Guid>(3),
        LaneId = row.Get<Guid>(4),
        Kind = AgentSessionKindContractText.Parse(row.Get<string>(5)),
        Status = AgentSessionStatusContractText.Parse(row.Get<string>(6)),
        Cwd = row.Get<string>(7),
        DeletedAt = row.GetNullable<DateTimeOffset>(8),
        ConciseResponses = row.Get<bool>(9),
        CompactCommandOutput = row.Get<bool>(10),
        CostUsd = row.Get<double>(11),
        EstimatedUsd = row.Get<double>(12),
        Tokens = row.Get<long>(13),
        LastSequence = row.Get<long>(14)
    };
}
