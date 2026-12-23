using System.Text;
using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Hooks;
using Laneforge.Agents.Common.Plugins;
using Laneforge.Agents.Common.Processes;

namespace Laneforge.Agents.Codex.Hooks;

[SingletonService]
internal sealed class CodexPluginStatus(CodexLocations locations, AgentExecutables executables, AgentCli cli, PluginFiles plugins, CodexHookTrust trust, IOptions<CodexOptions> options)
{
    public async Task<AgentHookInstallState> InspectAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        var lookup = await executables.FindAsync(locations.InstallQuery(settings), cancellationToken);
        if (!lookup.Found)
        {
            return new AgentHookInstallState(AgentHookInstallStatus.CliMissing, AgentHookMessages.CliMissing(CodexAgent.Definition));
        }

        var result = await cli.RunAsync(
            new AgentProcessStart(lookup.Path!, ["plugin", "list", "--json", "--marketplace", LaneforgePlugin.Marketplace], null, locations.Environment(settings)),
            options.Value.RequestTimeout,
            cancellationToken);
        if (!result.Succeeded || Read(result.Output) is not { } state)
        {
            return new AgentHookInstallState(AgentHookInstallStatus.CheckFailed, AgentHookMessages.PluginsUnreadable(CodexAgent.Definition));
        }

        if (!state.Listed)
        {
            return new AgentHookInstallState(AgentHookInstallStatus.NotInstalled, null);
        }

        if (plugins.Version(CodexAgent.Id) is { } expected && state.Version is { } installed && !string.Equals(expected, installed, StringComparison.Ordinal))
        {
            return new AgentHookInstallState(AgentHookInstallStatus.Outdated, AgentHookMessages.VersionMismatch(installed, expected));
        }

        IReadOnlyList<CodexPluginHook> hooks;
        try
        {
            hooks = await trust.ListAsync(settings, cancellationToken);
        }
        catch (Exception exception) when (exception is CodexRpcException or AgentStartFailedException or AgentUnavailableException or IOException)
        {
            return new AgentHookInstallState(AgentHookInstallStatus.CheckFailed, AgentHookMessages.TrustUnreadable(CodexAgent.Definition));
        }

        foreach (var hook in hooks)
        {
            if (hook.NeedsTrust)
            {
                return new AgentHookInstallState(AgentHookInstallStatus.Untrusted, null);
            }
        }

        return new AgentHookInstallState(AgentHookInstallStatus.Installed, null);
    }

    public static CodexPluginState? Read(string output)
    {
        if (!JsonLine.TryRead(Encoding.UTF8.GetBytes(output.Trim()), CodexJsonContext.Default.CodexPluginList, out var list) || list.Installed is not { } installed)
        {
            return null;
        }

        foreach (var entry in installed)
        {
            if (entry is { PluginId: LaneforgePlugin.Id, Enabled: true })
            {
                return new CodexPluginState(true, entry.Version);
            }
        }

        return new CodexPluginState(false, null);
    }
}
