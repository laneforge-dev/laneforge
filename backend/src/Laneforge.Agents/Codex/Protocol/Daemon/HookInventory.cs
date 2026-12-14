using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Daemon;

internal sealed record HookInventory
{
    [JsonPropertyName("hooks")]
    public IReadOnlyList<HookEntry>? Hooks { get; init; }

    [JsonPropertyName("warnings")]
    public IReadOnlyList<string>? Warnings { get; init; }

    [JsonPropertyName("errors")]
    public IReadOnlyList<string>? Errors { get; init; }
}
