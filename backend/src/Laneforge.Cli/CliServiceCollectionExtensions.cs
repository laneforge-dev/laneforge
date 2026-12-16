using Laneforge.App.Abstraction.Live;
using Laneforge.Cli.Live;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Cli;

internal static class CliServiceCollectionExtensions
{
    public static IServiceCollection AddCli(this IServiceCollection services)
    {
        services.AddLaneforgeCliServices();
        services.Replace(ServiceDescriptor.Singleton<ILiveApp, RemoteLiveApp>());
        return services;
    }
}
