using System.Text.Json.Serialization;
using Laneforge.Core.Pricing.Models;

namespace Laneforge.Core.Pricing;

[JsonSerializable(typeof(ModelPriceTable))]
internal sealed partial class PricingJsonContext : JsonSerializerContext;
