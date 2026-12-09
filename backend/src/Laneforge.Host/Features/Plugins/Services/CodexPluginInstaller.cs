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
    private const string MissingCli = "The codex command was not found. Install Codex first.";

    public AgentVendor Vendor => AgentVendor.Codex;

    public async Task InstallAsync(CancellationToken cancellationToken)
    {
        var executable = Executable() ?? throw new PluginInstallFailedException(MissingCli);
        var source = steps.SourceDirectory("codex");

        await steps.TryRunAsync(executable, ["plugin", "remove", LaneforgePlugin.Id], cancellationToken);
        await steps.TryRunAsync(executable, ["plugin", "marketplace", "remove", LaneforgePlugin.Marketplace], cancellationToken);
        await steps.RunAsync(executable, ["plugin", "marketplace", "add", source], InstallFailed, cancellationToken);
        await steps.RunAsync(executable, ["plugin", "add", LaneforgePlugin.Id], InstallFailed, cancellationToken);
        try
        {
            await hookTrust.TrustAsync(executable, HomeDirectory, cancellationToken);
        }
        catch (CodexHookTrustException exception)
        {
            throw new PluginInstallFailedException(exception.Message);
        }
    }

    public async Task RemoveAsync(CancellationToken cancellationToken)
    {
        var executable = Executable() ?? throw new PluginRemoveFailedException(MissingCli);

        try
        {
            await hookTrust.UntrustAsync(executable, HomeDirectory, cancellationToken);
        }
        catch (CodexHookTrustException exception)
        {
            throw new PluginRemoveFailedException(exception.Message);
        }

        await steps.RunAsync(executable, ["plugin", "remove", LaneforgePlugin.Id], RemoveFailed, cancellationToken);
        await steps.TryRunAsync(executable, ["plugin", "marketplace", "remove", LaneforgePlugin.Marketplace], cancellationToken);
    }

    private static string HomeDirectory => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    private string? Executable() => executables.TryResolve("codex", codexOptions.Value.ExecutablePath);

    private static Exception InstallFailed(string message) => new PluginInstallFailedException(message);

    private static Exception RemoveFailed(string message) => new PluginRemoveFailedException(message);
}
