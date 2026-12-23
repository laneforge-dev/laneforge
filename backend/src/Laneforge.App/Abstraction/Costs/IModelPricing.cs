using Laneforge.Agents.Models.Events;

namespace Laneforge.App.Abstraction.Costs;

internal interface IModelPricing
{
    string? Normalize(string? model);
    long? ContextWindow(string? model);
    double? Estimate(AgentUsage usage);
}
