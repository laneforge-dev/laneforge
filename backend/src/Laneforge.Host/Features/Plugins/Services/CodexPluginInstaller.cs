using Laneforge.Core.Agents.Codex;
using Laneforge.Core.Agents.Common;
using Laneforge.Host.Features.Plugins.Exceptions;

namespace Laneforge.Host.Features.Plugins.Services;

[SingletonService(typeof(IPluginInstaller))]
internal sealed class CodexPluginInstaller(
    IAgentExecutableLocator executables,
    PluginInstallSteps steps,
    CodexHookTrustClient hookTrust,
    IOptions<CodexOptions> codexOptions) : IPluginInstaller
{
    public AgentVendor Vendor => AgentVendor.Codex;

    public async Task InstallAsync(CancellationToken cancellationToken)
    {
        var executable = executables.TryResolve("codex", codexOptions.Value.ExecutablePath)
            ?? throw new PluginInstallFailedException("The codex command was not found. Install Codex first.");
        var source = steps.SourceDirectory("codex");

        await steps.TryRunAsync(executable, ["plugin", "remove", LaneforgePlugin.Id], cancellationToken);
        await steps.TryRunAsync(executable, ["plugin", "marketplace", "remove", LaneforgePlugin.Marketplace], cancellationToken);
        await steps.RunAsync(executable, ["plugin", "marketplace", "add", source], cancellationToken);
        await steps.RunAsync(executable, ["plugin", "add", LaneforgePlugin.Id], cancellationToken);
        try
        {
            await hookTrust.TrustAsync(
                executable,
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                cancellationToken);
        }
        catch (CodexHookTrustException exception)
        {
            throw new PluginInstallFailedException(exception.Message);
        }
    }
}
