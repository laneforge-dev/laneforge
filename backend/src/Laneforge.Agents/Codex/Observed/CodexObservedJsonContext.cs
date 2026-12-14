using System.Text.Json.Serialization;
using Laneforge.Agents.Common.Observed;

namespace Laneforge.Agents.Codex.Observed;

[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ObservedCursorData<CodexObservedState>))]
internal sealed partial class CodexObservedJsonContext : JsonSerializerContext;
