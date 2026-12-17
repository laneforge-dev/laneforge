using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Daemon;

internal sealed record ConfigBatchWriteParams(
    [property: JsonPropertyName("edits")] IReadOnlyList<ConfigEdit> Edits,
    [property: JsonPropertyName("reloadUserConfig")] bool ReloadUserConfig);
