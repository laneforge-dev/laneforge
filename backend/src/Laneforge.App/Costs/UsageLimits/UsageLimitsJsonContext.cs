using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Agents.Models.UsageLimits;

namespace Laneforge.App.Costs.UsageLimits;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(UsageLimitReading))]
internal sealed partial class UsageLimitsJsonContext : JsonSerializerContext;
