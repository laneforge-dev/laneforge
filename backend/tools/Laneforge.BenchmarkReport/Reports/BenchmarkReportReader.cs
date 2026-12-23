using System.Text.Json;

namespace Laneforge.BenchmarkReport.Reports;

internal static class BenchmarkReportReader
{
    public static IReadOnlyList<ScenarioResult> Read(string reportPath) => ReadRun(reportPath).Scenarios;

    public static BenchmarkRunReport ReadRun(string reportPath)
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(reportPath));
        return Parse(document.RootElement, CounterFile.ReadNextTo(reportPath));
    }

    public static BenchmarkRunReport Parse(JsonElement root, IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> counters)
    {
        var host = root.GetProperty("HostEnvironmentInfo");
        var machine = new MachineInfo(
            Text(host, "ProcessorName"),
            OperatingSystemOf(Text(host, "OsVersion")),
            RuntimeOf(Text(host, "RuntimeVersion")),
            Text(host, "BenchmarkDotNetVersion"));
        List<ScenarioResult> scenarios = [];
        foreach (var benchmark in root.GetProperty("Benchmarks").EnumerateArray())
        {
            var key = new ScenarioKey(Text(benchmark, "Type"), Text(benchmark, "Method"), Text(benchmark, "Parameters"));
            var median = benchmark.GetProperty("Statistics").GetProperty("Median").GetDouble();
            var allocated = benchmark.TryGetProperty("Memory", out var memory) && memory.ValueKind == JsonValueKind.Object
                ? memory.GetProperty("BytesAllocatedPerOperation").GetInt64()
                : 0;
            var scenarioCounters = counters.TryGetValue(key.ToString(), out var found)
                ? found
                : new Dictionary<string, double>(StringComparer.Ordinal);
            scenarios.Add(new ScenarioResult(key, median, allocated, scenarioCounters));
        }

        return new BenchmarkRunReport(machine, scenarios);
    }

    private static string Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";

    private static string RuntimeOf(string runtimeVersion)
    {
        var open = runtimeVersion.IndexOf(" (", StringComparison.Ordinal);
        return open < 0 ? runtimeVersion : runtimeVersion[..open];
    }

    private static string OperatingSystemOf(string osVersion)
    {
        var open = osVersion.IndexOf(" (", StringComparison.Ordinal);
        return open < 0 ? osVersion : osVersion[..open];
    }
}
