using System.Text.Json.Serialization;

namespace Laneforge.Core.Pricing.Models;

internal record ModelRates
{
    [JsonPropertyName("input")]
    public double Input { get; init; }

    [JsonPropertyName("output")]
    public double Output { get; init; }

    [JsonPropertyName("cacheWrite")]
    public double? CacheWrite { get; init; }

    [JsonPropertyName("cacheRead")]
    public double? CacheRead { get; init; }
}
