using System.Text.Json.Serialization;

namespace Laneforge.Agents.Common.Hooks;

[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ShareFilePayloadJson))]
internal sealed partial class HooksJsonContext : JsonSerializerContext;
