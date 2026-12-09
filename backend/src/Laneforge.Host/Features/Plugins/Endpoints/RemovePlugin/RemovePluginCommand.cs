using Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;

namespace Laneforge.Host.Features.Plugins.Endpoints.RemovePlugin;

internal sealed record RemovePluginCommand(AgentVendor Vendor) : ICommand<GetPluginsResponse>;
