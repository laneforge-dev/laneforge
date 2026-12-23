using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Requests;

internal sealed record ModelListParams(
    [property: JsonPropertyName("cursor")] string? Cursor,
    [property: JsonPropertyName("includeHidden")] bool IncludeHidden,
    [property: JsonPropertyName("limit")] int Limit);
