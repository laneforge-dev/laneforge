using System.Text.Json.Serialization;

namespace Laneforge.App.Costs.Pricing;

[JsonSerializable(typeof(ModelPriceTable))]
internal sealed partial class PricingJsonContext : JsonSerializerContext;
