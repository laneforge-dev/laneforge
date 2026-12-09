using Laneforge.Contracts.Features.Plugins.Models;

namespace Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;

public sealed record GetPluginsResponse(IReadOnlyList<PluginStateContract> Plugins);
