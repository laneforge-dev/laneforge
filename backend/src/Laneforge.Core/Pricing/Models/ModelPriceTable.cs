using System.Text.Json.Serialization;

namespace Laneforge.Core.Pricing.Models;

internal sealed record ModelPriceTable
{
    [JsonPropertyName("asOf")]
    public string? AsOf { get; init; }

    [JsonPropertyName("models")]
    public IReadOnlyList<ModelPrice> Models { get; init; } = [];
}
