using System.Text.Json;
using Laneforge.Core.Abstraction.Pricing;
using Laneforge.Core.Pricing.Models;

namespace Laneforge.Core.Pricing;

[SingletonService(typeof(IModelPricing))]
internal sealed class ModelPricing : IModelPricing
{
    private const string ResourceName = "Laneforge.Core.Pricing.model-prices.json";

    private readonly Dictionary<string, ModelPrice> _prices;

    public ModelPricing()
    {
        var table = LoadEmbedded();
        PricesAsOf = table.AsOf;
        _prices = new Dictionary<string, ModelPrice>(StringComparer.Ordinal);
        foreach (var price in table.Models)
        {
            foreach (var id in price.Ids)
            {
                _prices[id] = price;
            }
        }
    }

    public string? PricesAsOf { get; }

    private ModelPrice? Find(string? model) =>
        ModelNames.Normalize(model) is { } name && _prices.TryGetValue(name, out var price) ? price : null;

    public string? Normalize(string? model) => ModelNames.Normalize(model);

    public long? ContextWindow(string? model) => Find(model)?.ContextWindow;

    public long PromptTokens(AgentUsage usage) => ModelCost.PromptTokens(usage);

    public double? Estimate(AgentUsage usage) =>
        Find(usage.Model) is { } price ? ModelCost.Compute(ModelCost.RatesFor(price, usage), usage) : null;

    public double? EstimateCredits(AgentUsage usage) =>
        Find(usage.Model)?.Credits is { } rates
            ? ModelCost.PerToken(usage.InputTokens * rates.Input
                                 + usage.CachedInputTokens * (rates.CacheRead ?? rates.Input)
                                 + usage.OutputTokens * rates.Output)
            : null;

    public double? EstimateAs(string? model, AgentUsage usage) =>
        Find(model) is { } price ? ModelCost.Compute(ModelCost.RatesFor(price, usage), usage) : null;

    public double? EstimateStandardInput(string? model, double tokens) =>
        Find(model) is { } price ? ModelCost.PerToken(tokens * price.Input) : null;

    public double? EstimateCacheReadSavings(string? model, double tokens) =>
        Find(model) is { } price
            ? ModelCost.PerToken(tokens * (price.Input - (price.CacheRead ?? price.Input)))
            : null;

    public (long Threshold, double Premium)? LongContextPremium(AgentUsage usage)
    {
        if (Find(usage.Model) is not { LongContext: { } longContext } price
            || PromptTokens(usage) <= longContext.Threshold)
        {
            return null;
        }

        return (longContext.Threshold, ModelCost.Compute(longContext, usage) - ModelCost.Compute(price, usage));
    }

    private static ModelPriceTable LoadEmbedded()
    {
        using var stream = typeof(ModelPricing).Assembly.GetManifestResourceStream(ResourceName)
                           ?? throw new InvalidOperationException($"The price table '{ResourceName}' is missing.");
        return JsonSerializer.Deserialize(stream, PricingJsonContext.Default.ModelPriceTable)
               ?? throw new InvalidOperationException("The price table is empty.");
    }
}
