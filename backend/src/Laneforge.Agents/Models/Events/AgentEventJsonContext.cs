using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Agents.Models.Events;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(AgentEvent))]
public sealed partial class AgentEventJsonContext : JsonSerializerContext;
