using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Agents.Common.Json;

[JsonSerializable(typeof(JsonElement))]
internal sealed partial class JsonElementContext : JsonSerializerContext;
