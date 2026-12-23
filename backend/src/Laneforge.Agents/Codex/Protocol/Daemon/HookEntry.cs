using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Daemon;

internal sealed record HookEntry
{
    [JsonPropertyName("key")]
    public string? Key { get; init; }

    [JsonPropertyName("pluginId")]
    public string? PluginId { get; init; }

    [JsonPropertyName("currentHash")]
    public string? CurrentHash { get; init; }

    [JsonPropertyName("trustStatus")]
    public string? TrustStatus { get; init; }
}
