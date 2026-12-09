using Laneforge.Core.Agents.ClaudeCode;
using Laneforge.Core.Agents.Common;
using Laneforge.Host.Features.Plugins.Exceptions;

namespace Laneforge.Host.Features.Plugins.Services;

[SingletonService(typeof(IPluginInstaller))]
internal sealed class ClaudeCodePluginInstaller(
    IAgentExecutableLocator executables,
    PluginInstallSteps steps,
    IOptions<ClaudeCodeOptions> claudeOptions) : IPluginInstaller
{
    private const string MissingCli = "The claude command was not found. Install Claude Code first.";

    public AgentVendor Vendor => AgentVendor.ClaudeCode;

    public async Task InstallAsync(CancellationToken cancellationToken)
    {
        var executable = Executable() ?? throw new PluginInstallFailedException(MissingCli);
        var source = steps.SourceDirectory("claude-code");

        await steps.TryRunAsync(executable, ["plugin", "marketplace", "remove", LaneforgePlugin.Marketplace], cancellationToken);
        await steps.RunAsync(executable, ["plugin", "marketplace", "add", source], InstallFailed, cancellationToken);
        await steps.RunAsync(executable, ["plugin", "install", LaneforgePlugin.Id, "--scope", "user"], InstallFailed, cancellationToken);
    }

    public async Task RemoveAsync(CancellationToken cancellationToken)
    {
        var executable = Executable() ?? throw new PluginRemoveFailedException(MissingCli);

        await steps.RunAsync(executable, ["plugin", "uninstall", LaneforgePlugin.Id, "--scope", "user"], RemoveFailed, cancellationToken);
        await steps.TryRunAsync(executable, ["plugin", "marketplace", "remove", LaneforgePlugin.Marketplace], cancellationToken);
    }

    private string? Executable() => executables.TryResolve("claude", claudeOptions.Value.ExecutablePath);

    private static Exception InstallFailed(string message) => new PluginInstallFailedException(message);

    private static Exception RemoveFailed(string message) => new PluginRemoveFailedException(message);
}
