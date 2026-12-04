using Laneforge.Core.Abstraction.Pricing;

namespace Laneforge.Host.Features.Costs.Services;

[SingletonService]
internal sealed class AgentEventPricer(IModelPricing pricing)
{
    public AgentEvent Price(AgentEvent agentEvent)
    {
        if (agentEvent.Kind != AgentEventKind.Usage)
        {
            return agentEvent;
        }

        var priced = agentEvent.Usage is { ContextWindow: null } usage && pricing.ContextWindow(usage.Model) is { } window
            ? agentEvent with { Usage = usage with { ContextWindow = window } }
            : agentEvent;

        if (priced.CostUsd is not null)
        {
            return priced.CostSource is null ? priced with { CostSource = CostSource.Reported } : priced;
        }

        return priced.Usage is { } pricedUsage && pricing.Estimate(pricedUsage) is { } estimate
            ? priced with { CostUsd = estimate, CostSource = CostSource.Estimated }
            : priced;
    }
}
