using Laneforge.Core.Agents.Common;
using Laneforge.Host.Features.Plugins.Exceptions;
using Laneforge.Host.Features.Plugins.Options;

namespace Laneforge.Host.Features.Plugins.Services;

[SingletonService]
internal sealed class PluginInstallSteps(AgentCliRunner cli, IOptions<PluginStatusOptions> options)
{
    public string SourceDirectory(string name)
    {
        var directory = Path.Combine(options.Value.PluginDirectory, name);
        return Directory.Exists(directory)
            ? directory
            : throw new PluginInstallFailedException(
                $"The plugin files are missing at {directory}. Run the Laneforge install script once.");
    }

    public async Task RunAsync(
        string executable,
        IReadOnlyList<string> arguments,
        Func<string, Exception> failure,
        CancellationToken cancellationToken)
    {
        if (await cli.RunAsync(executable, arguments, options.Value.InstallTimeout, cancellationToken) is null)
        {
            throw failure($"'{Path.GetFileNameWithoutExtension(executable)} {string.Join(' ', arguments)}' failed.");
        }
    }

    public Task TryRunAsync(string executable, IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        cli.RunAsync(executable, arguments, options.Value.InstallTimeout, cancellationToken);
}
