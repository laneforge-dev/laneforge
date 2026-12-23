using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Responses;

internal sealed record ModelListResult
{
    [JsonPropertyName("data")]
    public IReadOnlyList<CodexModelEntry>? Data { get; init; }

    [JsonPropertyName("nextCursor")]
    public string? NextCursor { get; init; }
}
