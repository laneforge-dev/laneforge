using System.Text;
using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Hooks;
using Laneforge.Agents.Common.Plugins;
using Laneforge.Agents.Common.Processes;

namespace Laneforge.Agents.Claude.Hooks;

[SingletonService]
internal sealed class ClaudePluginStatus(ClaudeLocations locations, ClaudeProcessEnvironment environment, AgentExecutables executables, AgentCli cli, PluginFiles plugins, IOptions<ClaudeOptions> options)
{
    private static readonly TimeSpan ListTimeout = TimeSpan.FromSeconds(10);

    public async Task<AgentHookInstallState> InspectAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        var lookup = await executables.FindAsync(locations.InstallQuery(settings), cancellationToken);
        if (!lookup.Found)
        {
            return new AgentHookInstallState(AgentHookInstallStatus.CliMissing, AgentHookMessages.CliMissing(ClaudeAgent.Definition));
        }

        var result = await cli.RunAsync(
            new AgentProcessStart(lookup.Path!, ["plugin", "list", "--json"], null, environment.Probe()),
            options.Value.ProbeTimeout > ListTimeout ? options.Value.ProbeTimeout : ListTimeout,
            cancellationToken);
        if (!result.Succeeded || Read(result.Output) is not { } state)
        {
            return new AgentHookInstallState(AgentHookInstallStatus.CheckFailed, AgentHookMessages.PluginsUnreadable(ClaudeAgent.Definition));
        }

        if (!state.Listed)
        {
            return new AgentHookInstallState(AgentHookInstallStatus.NotInstalled, null);
        }

        return plugins.Version(ClaudeAgent.Id) is { } expected && state.Version is { } installed && !string.Equals(expected, installed, StringComparison.Ordinal)
            ? new AgentHookInstallState(AgentHookInstallStatus.Outdated, AgentHookMessages.VersionMismatch(installed, expected))
            : new AgentHookInstallState(AgentHookInstallStatus.Installed, null);
    }

    public static ClaudePluginState? Read(string output)
    {
        var bytes = Encoding.UTF8.GetBytes(output.Trim());
        if (bytes.Length == 0 || bytes[0] != (byte)'[')
        {
            return null;
        }

        try
        {
            var entries = System.Text.Json.JsonSerializer.Deserialize(bytes, ClaudeToolsJsonContext.Default.ClaudePluginEntryArray);
            if (entries is null)
            {
                return null;
            }

            foreach (var entry in entries)
            {
                if (entry is { Id: LaneforgePlugin.Id, Scope: "user", Enabled: true })
                {
                    return new ClaudePluginState(true, entry.Version);
                }
            }

            return new ClaudePluginState(false, null);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
