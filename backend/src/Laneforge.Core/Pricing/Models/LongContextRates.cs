using System.Text.Json.Serialization;

namespace Laneforge.Core.Pricing.Models;

internal sealed record LongContextRates : ModelRates
{
    [JsonPropertyName("threshold")]
    public long Threshold { get; init; }
}
