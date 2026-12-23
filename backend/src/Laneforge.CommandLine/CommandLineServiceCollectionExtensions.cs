using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.CommandLine;

public static class CommandLineServiceCollectionExtensions
{
    public static IServiceCollection AddCommandLine(this IServiceCollection services) =>
        services.AddLaneforgeCommandLineServices();
}
