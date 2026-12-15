using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Text.Json;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Costs;

namespace Laneforge.App.Costs.Pricing;

[SingletonService(typeof(IModelPricing))]
internal sealed class ModelPricing : IModelPricing
{
    public const int MaximumMemoizedModels = 256;

    private const string ResourceName = "Laneforge.App.Costs.Pricing.model-prices.json";

    private readonly FrozenDictionary<string, ModelPrice> _prices;
    private readonly ConcurrentDictionary<string, ModelPriceLookup> _lookups = new(StringComparer.Ordinal);

    public ModelPricing()
    {
        var table = LoadEmbedded();
        PricesAsOf = table.AsOf;
        _prices = Index(table);
    }

    public string? PricesAsOf { get; }

    public int MemoizedCount => _lookups.Count;

    public string? Normalize(string? model) => Lookup(model).Name;

    public long? ContextWindow(string? model) => Lookup(model).Price?.ContextWindow;

    public double? Estimate(AgentUsage usage) => EstimateAs(usage.Model, usage);

    public double? EstimateCredits(AgentUsage usage) =>
        Lookup(usage.Model).Price?.Credits is { } rates
            ? ModelCost.PerToken(usage.InputTokens * rates.Input
                                 + usage.CachedInputTokens * (rates.CacheRead ?? rates.Input)
                                 + usage.OutputTokens * rates.Output)
            : null;

    public double? EstimateAs(string? model, AgentUsage usage) =>
        Lookup(model).Price is { } price ? ModelCost.Compute(ModelCost.RatesFor(price, usage), usage) : null;

    public double? EstimateStandardInput(string? model, double tokens) =>
        Lookup(model).Price is { } price ? ModelCost.PerToken(tokens * price.Input) : null;

    public double? EstimateCacheReadSavings(string? model, double tokens) =>
        Lookup(model).Price is { } price
            ? ModelCost.PerToken(tokens * (price.Input - (price.CacheRead ?? price.Input)))
            : null;

    public LongContextPremium? LongContextPremium(AgentUsage usage)
    {
        if (Lookup(usage.Model).Price is not { LongContext: { } longContext } price
            || ModelCost.PromptTokens(usage) <= longContext.Threshold)
        {
            return null;
        }

        return new LongContextPremium(longContext.Threshold, ModelCost.Compute(longContext, usage) - ModelCost.Compute(price, usage));
    }

    internal ModelPriceLookup Lookup(string? model)
    {
        if (string.IsNullOrWhiteSpace(model))
        {
            return default;
        }

        if (_lookups.TryGetValue(model, out var cached))
        {
            return cached;
        }

        var name = ModelNames.Normalize(model);
        var lookup = new ModelPriceLookup(name, name is not null && _prices.TryGetValue(name, out var price) ? price : null);
        if (_lookups.Count < MaximumMemoizedModels)
        {
            _lookups.TryAdd(model, lookup);
        }

        return lookup;
    }

    private static FrozenDictionary<string, ModelPrice> Index(ModelPriceTable table)
    {
        var prices = new Dictionary<string, ModelPrice>(StringComparer.Ordinal);
        foreach (var price in table.Models)
        {
            foreach (var id in price.Ids)
            {
                prices[id] = price;
            }
        }

        return prices.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static ModelPriceTable LoadEmbedded()
    {
        using var stream = typeof(ModelPricing).Assembly.GetManifestResourceStream(ResourceName)
                           ?? throw new InvalidOperationException($"The price table '{ResourceName}' is missing.");
        return JsonSerializer.Deserialize(stream, PricingJsonContext.Default.ModelPriceTable)
               ?? throw new InvalidOperationException("The price table is empty.");
    }
}
