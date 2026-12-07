using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Core.Agents.UsageLimits;

namespace Laneforge.Core.Agents.Json;

[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web,
    UseStringEnumConverter = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(UsageLimitReading))]
internal sealed partial class UsageLimitJsonContext : JsonSerializerContext;
