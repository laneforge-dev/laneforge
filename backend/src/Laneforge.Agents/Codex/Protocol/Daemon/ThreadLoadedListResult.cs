using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Daemon;

internal sealed record ThreadLoadedListResult
{
    [JsonPropertyName("data")]
    public IReadOnlyList<string>? Data { get; init; }
}
