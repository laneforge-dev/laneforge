using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Plugins;

internal sealed record CodexPluginEntry
{
    [JsonPropertyName("pluginId")]
    public string? PluginId { get; init; }

    [JsonPropertyName("enabled")]
    public bool? Enabled { get; init; }

    [JsonPropertyName("version")]
    public string? Version { get; init; }
}
