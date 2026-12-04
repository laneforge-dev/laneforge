using System.Text.Json.Serialization;

namespace Laneforge.Core.Pricing.Models;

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
}
