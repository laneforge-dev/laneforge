using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Daemon;

internal sealed record HooksListResult
{
    [JsonPropertyName("data")]
    public IReadOnlyList<HookInventory>? Data { get; init; }
}
