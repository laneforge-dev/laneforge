using Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;

namespace Laneforge.Host.Features.Plugins.Endpoints.InstallPlugin;

internal sealed record InstallPluginCommand(AgentVendor Vendor) : ICommand<GetPluginsResponse>;
