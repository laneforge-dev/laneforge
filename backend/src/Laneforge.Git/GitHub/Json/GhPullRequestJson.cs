using System.Text.Json.Serialization;

namespace Laneforge.Git.GitHub.Json;

internal sealed record GhPullRequestJson(
    [property: JsonPropertyName("number")] int Number,
    [property: JsonPropertyName("title")] string? Title,
    [property: JsonPropertyName("url")] string? Url,
    [property: JsonPropertyName("state")] string? State,
    [property: JsonPropertyName("isDraft")] bool IsDraft,
    [property: JsonPropertyName("reviewDecision")] string? ReviewDecision,
    [property: JsonPropertyName("mergeable")] string? Mergeable,
    [property: JsonPropertyName("statusCheckRollup")] IReadOnlyList<GhCheckJson>? StatusCheckRollup);
