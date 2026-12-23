namespace Laneforge.BenchmarkReport;

internal static class BenchmarkReportServiceCollectionExtensions
{
    public static IServiceCollection AddBenchmarkReport(this IServiceCollection services) =>
        services.AddLaneforgeBenchmarkReportServices();
}
