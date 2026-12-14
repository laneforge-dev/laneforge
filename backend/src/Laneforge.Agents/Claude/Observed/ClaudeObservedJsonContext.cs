using System.Text.Json.Serialization;
using Laneforge.Agents.Common.Observed;

namespace Laneforge.Agents.Claude.Observed;

[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ObservedCursorData<ClaudeObservedState>))]
internal sealed partial class ClaudeObservedJsonContext : JsonSerializerContext;
