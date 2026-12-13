namespace Laneforge.Cli;

internal static class CliServiceCollectionExtensions
{
    public static IServiceCollection AddCli(this IServiceCollection services)
    {
        services.AddLaneforgeCliServices();
        return services;
    }
}
