using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Daemon;

internal sealed record HookInventory
{
    [JsonPropertyName("hooks")]
    public IReadOnlyList<HookEntry>? Hooks { get; init; }
}
