using System.Text.Json;
using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.Agents.Common.Plugins;

[SingletonService]
internal sealed class PluginFiles(ILaneforgeDirectories directories)
{
    private const string PluginFolder = "laneforge";

    public string Marketplace(AgentId agent) => Path.Combine(directories.Plugins, agent.Value);

    public string Installed(AgentId agent) => Path.Combine(Marketplace(agent), PluginFolder);

    public bool IsComplete(string plugin) => Manifest(plugin) is not null;

    public string? Version(AgentId agent)
    {
        if (Manifest(Installed(agent)) is not { } manifest)
        {
            return null;
        }

        try
        {
            using var stream = File.OpenRead(manifest);
            using var document = JsonDocument.Parse(stream);
            return document.RootElement.ValueKind == JsonValueKind.Object
                   && document.RootElement.TryGetProperty("version", out var version)
                   && version.ValueKind == JsonValueKind.String
                ? version.GetString()
                : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private static string? Manifest(string plugin)
    {
        foreach (var folder in (ReadOnlySpan<string>)[".claude-plugin", ".codex-plugin"])
        {
            var path = Path.Combine(plugin, folder, "plugin.json");
            if (File.Exists(path))
            {
                return path;
            }
        }

        return null;
    }
}
