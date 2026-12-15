using Laneforge.Agents.Abstraction;
using Laneforge.App.Costs.UsageLimits.Mapping;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Costs.Responses;

namespace Laneforge.App.Costs.UsageLimits.Get;

[SingletonService]
internal sealed class UsageLimitsView(IAgentFactory agents, UsageLimitsState state, IOptions<UsageLimitsOptions> options, TimeProvider timeProvider)
{
    public GetUsageLimitsResponse Read()
    {
        var now = timeProvider.GetUtcNow();
        List<UsageLimitsSnapshotContract> snapshots = [];
        foreach (var agent in agents.All)
        {
            if (agent.Descriptor.HasUsageLimits)
            {
                snapshots.Add(UsageLimitMapping.ToContract(state.Get(agent.Descriptor.Id), now, options.Value.StaleAfter));
            }
        }

        return new GetUsageLimitsResponse(snapshots);
    }
}
