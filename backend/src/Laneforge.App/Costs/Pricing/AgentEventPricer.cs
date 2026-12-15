using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Costs;

namespace Laneforge.App.Costs.Pricing;

[SingletonService]
internal sealed class AgentEventPricer(IModelPricing pricing)
{
    public UsageReported Price(UsageReported usage)
    {
        var priced = usage.Usage is { ContextWindow: null } current && pricing.ContextWindow(current.Model) is { } window
            ? usage with { Usage = current with { ContextWindow = window } }
            : usage;

        if (priced.Cost.TurnUsd is not null)
        {
            return priced;
        }

        return pricing.Estimate(priced.Usage) is { } estimate
            ? priced with { Cost = priced.Cost with { TurnUsd = estimate, Source = AgentCostSource.Estimated } }
            : priced;
    }
}
