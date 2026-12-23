using Laneforge.BenchmarkReport.Abstraction.Running;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.BenchmarkReport.IntegrationTests.Support;

internal static class BenchmarkReportHarness
{
    public const string Targets = """
        | Scenario | Case | Target | Reason |
        |---|---|---|---|
        | AgentsHooksBenchmarks | * | 2 ms | Claude Code blocks on every hook call |

        | Case | Target | Reason |
        |---|---|---|
        | `Hook command, median` | 100 ms | the agent waits for it |
        """;

    public static ToolHarness Create(RecordingCommandRunner? runner = null)
    {
        var tool = new ToolHarness(
            BenchmarkReportApp.RunAsync,
            services => services.AddSingleton<ICommandRunner>(runner ?? new RecordingCommandRunner()));
        tool.WriteFile(Targets, "backend", "benchmarks", "targets.md");
        return tool;
    }

    public static void WriteReport(ToolHarness tool, string side, double parseMedian)
    {
        tool.WriteFile(Report(parseMedian), "backend", "benchmarks", "artifacts", side, "results", "Laneforge.AgentsHooksBenchmarks-report-full.json");
    }

    public static string Report(double parseMedian) =>
        "{\"HostEnvironmentInfo\":{\"ProcessorName\":\"Apple M5\",\"OsVersion\":\"macOS 27.2.1 (Darwin)\",\"RuntimeVersion\":\".NET 10.0.15 (10.0.15)\",\"BenchmarkDotNetVersion\":\"0.15.8\"},"
        + "\"Benchmarks\":[{\"Type\":\"AgentsHooksBenchmarks\",\"Method\":\"Parse\",\"Parameters\":\"\",\"Statistics\":{\"Median\":"
        + parseMedian.ToString(System.Globalization.CultureInfo.InvariantCulture)
        + "},\"Memory\":{\"BytesAllocatedPerOperation\":2048}}]}";
}
