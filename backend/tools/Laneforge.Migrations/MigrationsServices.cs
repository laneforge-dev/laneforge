using Laneforge.CommandLine;

namespace Laneforge.Migrations;

internal static class MigrationsServices
{
    public static IServiceCollection AddCommandServices(this IServiceCollection services, TerminalStreams streams) =>
        services
            .AddSingleton(streams)
            .AddCommandLine()
            .AddMigrations();
}
