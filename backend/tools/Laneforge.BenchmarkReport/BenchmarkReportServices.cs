using Laneforge.CommandLine;

namespace Laneforge.BenchmarkReport;

internal static class BenchmarkReportServices
{
    public static IServiceCollection AddCommandServices(this IServiceCollection services, TerminalStreams streams) =>
        services
            .AddSingleton(streams)
            .AddCommandLine()
            .AddBenchmarkReport();
}
