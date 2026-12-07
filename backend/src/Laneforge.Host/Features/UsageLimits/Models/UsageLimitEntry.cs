using Laneforge.Core.Agents.UsageLimits;

namespace Laneforge.Host.Features.UsageLimits.Models;

internal sealed record UsageLimitEntry(
    AgentVendor Provider,
    UsageLimitReading? LastGood,
    DateTimeOffset? FetchedAt,
    UsageLimitReading? LastAttempt,
    DateTimeOffset? RefreshedAt,
    int Failures,
    DateTimeOffset NextRefreshAt)
{
    public static UsageLimitEntry Empty(AgentVendor provider) => new(provider, null, null, null, null, 0, DateTimeOffset.MinValue);
}
