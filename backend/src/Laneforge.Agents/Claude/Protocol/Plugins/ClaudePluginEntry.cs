using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Plugins;

internal sealed record ClaudePluginEntry
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("scope")]
    public string? Scope { get; init; }

    [JsonPropertyName("enabled")]
    public bool? Enabled { get; init; }

    [JsonPropertyName("version")]
    public string? Version { get; init; }
}
