using Laneforge.Contracts.Features.Plugins.Models;

namespace Laneforge.Host.Abstraction.Plugins;

internal interface IPluginProbe
{
    AgentVendor Vendor { get; }

    Task<PluginStatusContract> ProbeAsync(CancellationToken cancellationToken);
}
