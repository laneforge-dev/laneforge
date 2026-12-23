using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Plugins;
using Laneforge.Agents.Common.Processes;

namespace Laneforge.Agents.Claude.Hooks;

[SingletonService]
internal sealed class ClaudePluginInstaller(ClaudeLocations locations, ClaudeProcessEnvironment environment, AgentExecutables executables, AgentCli cli, PluginFiles plugins)
{
    private const string MissingCli = "The claude command was not found. Install Claude Code first.";
    private static readonly TimeSpan StepTimeout = TimeSpan.FromMinutes(2);

    public async Task InstallAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        var executable = await ExecutableAsync(settings, cancellationToken);
        var source = plugins.Marketplace(ClaudeAgent.Id);
        if (!plugins.IsComplete(plugins.Installed(ClaudeAgent.Id)))
        {
            throw new AgentHookInstallException(ClaudeAgent.Id, $"The plugin files are missing at {source}. Reinstall the plugin in Settings.", new AgentFailure(AgentFailureReason.PluginFilesMissing, Subject: source));
        }

        await TryRunAsync(executable, ["plugin", "uninstall", LaneforgePlugin.Id, "--scope", "user"], cancellationToken);
        await TryRunAsync(executable, ["plugin", "marketplace", "remove", LaneforgePlugin.Marketplace], cancellationToken);
        await RunAsync(executable, ["plugin", "marketplace", "add", source], cancellationToken);
        await RunAsync(executable, ["plugin", "install", LaneforgePlugin.Id, "--scope", "user"], cancellationToken);
    }

    public async Task RemoveAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        var executable = await ExecutableAsync(settings, cancellationToken);
        await RunAsync(executable, ["plugin", "uninstall", LaneforgePlugin.Id, "--scope", "user"], cancellationToken);
        await TryRunAsync(executable, ["plugin", "marketplace", "remove", LaneforgePlugin.Marketplace], cancellationToken);
    }

    private async Task<string> ExecutableAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        var lookup = await executables.FindAsync(locations.InstallQuery(settings), cancellationToken);
        return lookup.Found ? lookup.Path! : throw new AgentHookInstallException(ClaudeAgent.Id, MissingCli, new AgentFailure(AgentFailureReason.CommandMissing));
    }

    private async Task RunAsync(string executable, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var result = await TryRunAsync(executable, arguments, cancellationToken);
        if (!result.Succeeded)
        {
            throw new AgentHookInstallException(ClaudeAgent.Id, $"'claude {string.Join(' ', arguments)}' failed. {result.Error}".Trim(), new AgentFailure(AgentFailureReason.CommandFailed, result.Error, $"claude {string.Join(' ', arguments)}"));
        }
    }

    private Task<AgentCliResult> TryRunAsync(string executable, IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        cli.RunAsync(new AgentProcessStart(executable, arguments, null, environment.Probe()), StepTimeout, cancellationToken);
}
