using System.Reflection;
using Laneforge.CommandLine;

namespace Laneforge.BenchmarkReport;

internal static class BenchmarkReportApp
{
    public static async Task<int> RunAsync(string[] args, TerminalStreams streams, Action<IServiceCollection>? configureServices = null)
    {
        ConsoleApp.Log = streams.Output.WriteLine;
        ConsoleApp.LogError = streams.Error.WriteLine;
        ConsoleApp.Version = typeof(BenchmarkReportApp).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        var app = ConsoleApp.Create();
        app.ConfigureServices(services =>
        {
            services.AddCommandServices(streams);
            configureServices?.Invoke(services);
        });
        app.UseFilter<BenchmarkReportErrorFilter>();
        return await CommandLineApp.RunAsync(args, streams, arguments => app.RunAsync(arguments));
    }
}
