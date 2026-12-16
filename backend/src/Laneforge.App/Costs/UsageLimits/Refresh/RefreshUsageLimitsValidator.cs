using Laneforge.Agents.Abstraction;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Costs.UsageLimits.Refresh;

internal sealed class RefreshUsageLimitsValidator(IAgentFactory agents) : IValidator<RefreshUsageLimitsCommand>
{
    public void Validate(RefreshUsageLimitsCommand message, ref ValidationErrors errors) =>
        errors.Require(message.AgentId is not { } agentId || HasUsageLimits(agentId), nameof(message.AgentId), ValidationTexts.Unknown("Agent", message.AgentId));

    private bool HasUsageLimits(string agentId)
    {
        var all = agents.All;
        for (var index = 0; index < all.Count; index++)
        {
            if (all[index].Descriptor.Id.Value == agentId)
            {
                return all[index].Descriptor.HasUsageLimits;
            }
        }

        return false;
    }
}
