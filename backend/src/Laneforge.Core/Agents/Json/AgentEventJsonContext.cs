using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Json;

[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web,
    UseStringEnumConverter = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(AgentEvent))]
internal sealed partial class AgentEventJsonContext : JsonSerializerContext;
