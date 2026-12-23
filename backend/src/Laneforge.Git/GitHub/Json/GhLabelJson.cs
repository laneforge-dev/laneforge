using System.Text.Json.Serialization;

namespace Laneforge.Git.GitHub.Json;

internal sealed record GhLabelJson([property: JsonPropertyName("name")] string? Name);
