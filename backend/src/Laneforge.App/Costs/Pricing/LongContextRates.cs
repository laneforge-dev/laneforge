using System.Text.Json.Serialization;

namespace Laneforge.App.Costs.Pricing;

internal sealed record LongContextRates : ModelRates
{
    [JsonPropertyName("threshold")]
    public long Threshold { get; init; }
}
