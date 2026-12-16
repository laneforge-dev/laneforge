using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Plugins;
using Laneforge.Agents.Common.Processes;

namespace Laneforge.Agents.Codex.Hooks;

[SingletonService]
internal sealed class CodexPluginInstaller(CodexLocations locations, AgentExecutables executables, AgentCli cli, PluginFiles plugins, CodexHookTrust trust)
{
    private const string MissingCli = "The codex command was not found. Install Codex first.";
    private static readonly TimeSpan StepTimeout = TimeSpan.FromMinutes(2);

    public async Task InstallAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        var executable = await ExecutableAsync(settings, cancellationToken);
        var source = plugins.Marketplace(CodexAgent.Id);
        if (!plugins.IsComplete(plugins.Installed(CodexAgent.Id)))
        {
            throw new AgentHookInstallException(CodexAgent.Id, $"The plugin files are missing at {source}. Run the Laneforge install script once.", new AgentFailure(AgentFailureReason.PluginFilesMissing, Subject: source));
        }

        await TryRunAsync(executable, settings, ["plugin", "remove", LaneforgePlugin.Id], cancellationToken);
        await TryRunAsync(executable, settings, ["plugin", "marketplace", "remove", LaneforgePlugin.Marketplace], cancellationToken);
        await RunAsync(executable, settings, ["plugin", "marketplace", "add", source], cancellationToken);
        await RunAsync(executable, settings, ["plugin", "add", LaneforgePlugin.Id], cancellationToken);
        await TrustAsync(settings, cancellationToken);
    }

    public Task TrustAsync(AgentSettings settings, CancellationToken cancellationToken) =>
        ChangeTrustAsync(() => trust.TrustAsync(settings, cancellationToken));

    public async Task RemoveAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        var executable = await ExecutableAsync(settings, cancellationToken);
        await ChangeTrustAsync(() => trust.UntrustAsync(settings, cancellationToken));
        await RunAsync(executable, settings, ["plugin", "remove", LaneforgePlugin.Id], cancellationToken);
        await TryRunAsync(executable, settings, ["plugin", "marketplace", "remove", LaneforgePlugin.Marketplace], cancellationToken);
    }

    private static async Task ChangeTrustAsync(Func<Task> change)
    {
        try
        {
            await change();
        }
        catch (Exception exception) when (exception is CodexRpcException or AgentStartFailedException or IOException)
        {
            throw new AgentHookInstallException(CodexAgent.Id, $"Codex did not accept the Laneforge hooks: {exception.Message}", AgentFailure.From(exception), exception);
        }
    }

    private async Task<string> ExecutableAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        var lookup = await executables.FindAsync(locations.InstallQuery(settings), cancellationToken);
        return lookup.Found ? lookup.Path! : throw new AgentHookInstallException(CodexAgent.Id, MissingCli, new AgentFailure(AgentFailureReason.CommandMissing));
    }

    private async Task RunAsync(string executable, AgentSettings settings, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var result = await TryRunAsync(executable, settings, arguments, cancellationToken);
        if (!result.Succeeded)
        {
            throw new AgentHookInstallException(CodexAgent.Id, $"'codex {string.Join(' ', arguments)}' failed. {result.Error}".Trim(), new AgentFailure(AgentFailureReason.CommandFailed, result.Error, $"codex {string.Join(' ', arguments)}"));
        }
    }

    private Task<AgentCliResult> TryRunAsync(string executable, AgentSettings settings, IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        cli.RunAsync(new AgentProcessStart(executable, arguments, null, locations.Environment(settings)), StepTimeout, cancellationToken);
}
