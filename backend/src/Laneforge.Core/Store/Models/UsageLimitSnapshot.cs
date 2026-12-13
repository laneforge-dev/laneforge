using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[StoreTable("usage_limit_snapshots")]
internal sealed record UsageLimitSnapshot
{
    public UsageLimitSnapshot()
    {
    }

    public UsageLimitSnapshot(AgentVendor provider, string payload, DateTimeOffset fetchedAt)
    {
        Provider = provider;
        Payload = payload;
        FetchedAt = fetchedAt;
    }

    [StoreKey]
    public AgentVendor Provider { get; set; }

    public string Payload { get; set; } = "";

    public DateTimeOffset FetchedAt { get; set => field = value.ToUniversalTime(); }
}
