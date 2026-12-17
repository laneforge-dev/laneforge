using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.Costs.UsageLimits;

internal sealed record UsageLimitRefreshRequest(Guid Id, AgentId? AgentId)
{
    public static UsageLimitRefreshRequest Create(AgentId? agentId) => new(Guid.NewGuid(), agentId);
}
