using Laneforge.Agents;
using Laneforge.App;
using Laneforge.Common;
using Laneforge.Git;
using Microsoft.Extensions.Configuration;

namespace Laneforge.Cli;

internal static class CliServices
{
    public static IServiceCollection AddHookServices(this IServiceCollection services, TerminalStreams streams) =>
        services
            .AddBase(streams)
            .AddAgents()
            .AddCli();

    public static IServiceCollection AddCommandServices(this IServiceCollection services, TerminalStreams streams) =>
        services
            .AddBase(streams)
            .AddGit()
            .AddAgents()
            .AddApp()
            .AddCli();

    private static IServiceCollection AddBase(this IServiceCollection services, TerminalStreams streams) =>
        services
            .AddSingleton(streams)
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddLogging()
            .AddCommon();
}
