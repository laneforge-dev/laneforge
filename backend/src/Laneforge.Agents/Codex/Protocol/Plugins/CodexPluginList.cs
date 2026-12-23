using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Plugins;

internal sealed record CodexPluginList
{
    [JsonPropertyName("installed")]
    public IReadOnlyList<CodexPluginEntry>? Installed { get; init; }
}
