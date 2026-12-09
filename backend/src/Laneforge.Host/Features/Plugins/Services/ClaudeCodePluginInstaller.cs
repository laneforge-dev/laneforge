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
    public AgentVendor Vendor => AgentVendor.ClaudeCode;

    public async Task InstallAsync(CancellationToken cancellationToken)
    {
        var executable = executables.TryResolve("claude", claudeOptions.Value.ExecutablePath)
            ?? throw new PluginInstallFailedException("The claude command was not found. Install Claude Code first.");
        var source = steps.SourceDirectory("claude-code");

        await steps.TryRunAsync(executable, ["plugin", "marketplace", "remove", LaneforgePlugin.Marketplace], cancellationToken);
        await steps.RunAsync(executable, ["plugin", "marketplace", "add", source], cancellationToken);
        await steps.RunAsync(executable, ["plugin", "install", LaneforgePlugin.Id, "--scope", "user"], cancellationToken);
    }
}
