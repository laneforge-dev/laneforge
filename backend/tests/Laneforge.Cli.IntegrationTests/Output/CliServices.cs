using Laneforge.Cli.Common.Output;
using Laneforge.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Cli.IntegrationTests.Output;

internal static class CliServices
{
    public static ServiceProvider Build(bool json, TextWriter output, TextWriter error) =>
        new ServiceCollection()
            .AddSingleton(new CliGlobalOptions(json))
            .AddSingleton(new TerminalStreams(output, error))
            .AddLaneforgeCoreServices()
            .AddlaneforgecliServices()
            .BuildServiceProvider();
}
