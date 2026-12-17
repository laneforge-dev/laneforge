using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Daemon;

internal sealed record ConfigEdit(
    [property: JsonPropertyName("keyPath")] string KeyPath,
    [property: JsonPropertyName("value"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] IReadOnlyDictionary<string, ConfigHookTrust>? Value,
    [property: JsonPropertyName("mergeStrategy")] string MergeStrategy);
