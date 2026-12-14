using Laneforge.Agents;
using Laneforge.Common;

namespace Laneforge.Cli;

internal static class CliServiceCollectionExtensions
{
    public static IServiceCollection AddCli(this IServiceCollection services)
    {
        services.AddLogging();
        services.AddCommon();
        services.AddAgents();
        services.AddLaneforgeCliServices();
        return services;
    }
}
