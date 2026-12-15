using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.UsageLimits;

namespace Laneforge.App.Costs.UsageLimits;

internal sealed record UsageLimitEntry(
    AgentId AgentId,
    UsageLimitReading? LastGood,
    DateTimeOffset? FetchedAt,
    UsageLimitReading? LastAttempt,
    DateTimeOffset? RefreshedAt,
    int Failures,
    DateTimeOffset NextRefreshAt)
{
    public const string NotReadYet = "Laneforge has not read usage limits yet.";

    public static UsageLimitEntry Empty(AgentId agentId) => new(agentId, null, null, null, null, 0, DateTimeOffset.MinValue);
}
