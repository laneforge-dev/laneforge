using Laneforge.Cli.Output;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Cli.IntegrationTests.Output;

internal static class OutputServices
{
    public static ServiceProvider Build(bool json, TextWriter output, TextWriter error) =>
        new ServiceCollection()
            .AddSingleton(new CliGlobalOptions(json))
            .AddCommandServices(new TerminalStreams(output, error, Stream.Null, Stream.Null, Stream.Null))
            .BuildServiceProvider();
}
