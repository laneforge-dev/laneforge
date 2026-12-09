using Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;

namespace Laneforge.Host.Features.Plugins.Endpoints.RecheckPlugins;

internal sealed record RecheckPluginsCommand : ICommand<GetPluginsResponse>;
