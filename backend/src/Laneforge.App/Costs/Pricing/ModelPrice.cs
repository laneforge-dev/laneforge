using System.Text.Json.Serialization;
using Laneforge.Agents.Models.Events;

namespace Laneforge.App.Costs.Pricing;

internal sealed record ModelPrice : ModelRates
{
    [JsonPropertyName("ids")]
    public IReadOnlyList<string> Ids { get; init; } = [];

    [JsonPropertyName("contextWindow")]
    public long? ContextWindow { get; init; }

    [JsonPropertyName("credits")]
    public ModelRates? Credits { get; init; }

    [JsonPropertyName("longContext")]
    public LongContextRates? LongContext { get; init; }

    public ModelRates RatesFor(AgentUsage usage) =>
        LongContext is { } longContext && ModelCost.PromptTokens(usage) > longContext.Threshold ? longContext : this;
}
