using System.Text.Json.Serialization;

namespace Laneforge.Git.GitHub.Json;

internal sealed record GhIssueJson(
    [property: JsonPropertyName("number")] int Number,
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("title")] string? Title,
    [property: JsonPropertyName("body")] string? Body,
    [property: JsonPropertyName("url")] string? Url,
    [property: JsonPropertyName("labels")] IReadOnlyList<GhLabelJson>? Labels);
