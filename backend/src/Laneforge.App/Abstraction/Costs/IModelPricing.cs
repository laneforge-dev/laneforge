using Laneforge.Agents.Models.Events;
using Laneforge.App.Costs.Pricing;

namespace Laneforge.App.Abstraction.Costs;

internal interface IModelPricing
{
    string? PricesAsOf { get; }
    string? Normalize(string? model);
    long? ContextWindow(string? model);
    double? Estimate(AgentUsage usage);
    double? EstimateCredits(AgentUsage usage);
    double? EstimateAs(string? model, AgentUsage usage);
    double? EstimateStandardInput(string? model, double tokens);
    double? EstimateCacheReadSavings(string? model, double tokens);
    LongContextPremium? LongContextPremium(AgentUsage usage);
}
