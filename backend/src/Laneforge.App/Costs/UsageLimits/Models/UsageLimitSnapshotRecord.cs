using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.Costs.UsageLimits.Models;

[StoreTable("usage_limit_snapshots")]
internal sealed class UsageLimitSnapshotRecord
{
    [StoreKey]
    public AgentId AgentId { get; set; }

    public string Payload { get; set; } = "";

    public DateTimeOffset FetchedAt { get; set => field = value.ToUniversalTime(); }
}
