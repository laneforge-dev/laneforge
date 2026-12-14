using Laneforge.Agents.Models.Events;

namespace Laneforge.App.Costs.Pricing;

[SingletonService]
internal sealed class AgentEventPricer
{
    public UsageReported Price(UsageReported usage) => usage;
}
