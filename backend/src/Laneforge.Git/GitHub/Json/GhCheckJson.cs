using System.Text.Json.Serialization;

namespace Laneforge.Git.GitHub.Json;

internal sealed record GhCheckJson(
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("conclusion")] string? Conclusion,
    [property: JsonPropertyName("state")] string? State);
