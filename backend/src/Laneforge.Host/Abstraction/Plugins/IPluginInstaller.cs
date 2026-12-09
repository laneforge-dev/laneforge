namespace Laneforge.Host.Abstraction.Plugins;

internal interface IPluginInstaller
{
    AgentVendor Vendor { get; }

    Task InstallAsync(CancellationToken cancellationToken);

    Task RemoveAsync(CancellationToken cancellationToken);
}
