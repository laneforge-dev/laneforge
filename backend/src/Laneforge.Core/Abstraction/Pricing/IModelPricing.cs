namespace Laneforge.Core.Abstraction.Pricing;

internal interface IModelPricing
{
    string? PricesAsOf { get; }

    string? Normalize(string? model);

    long? ContextWindow(string? model);

    long PromptTokens(AgentUsage usage);

    double? Estimate(AgentUsage usage);

    double? EstimateCredits(AgentUsage usage);

    double? EstimateAs(string? model, AgentUsage usage);

    double? EstimateStandardInput(string? model, double tokens);

    double? EstimateCacheReadSavings(string? model, double tokens);

    (long Threshold, double Premium)? LongContextPremium(AgentUsage usage);
}
