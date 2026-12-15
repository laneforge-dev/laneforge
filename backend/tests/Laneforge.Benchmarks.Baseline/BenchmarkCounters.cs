using System.Globalization;

namespace Laneforge.Benchmarks.Baseline;

internal static class BenchmarkCounters
{
    public const string Variable = "LANEFORGE_BENCH_ARTIFACTS";
    public const string FileName = "counters.tsv";

    public static void Write(string scenario, string counter, double value)
    {
        var artifacts = Environment.GetEnvironmentVariable(Variable);
        if (string.IsNullOrEmpty(artifacts))
        {
            return;
        }

        Directory.CreateDirectory(artifacts);
        File.AppendAllText(Path.Combine(artifacts, FileName), string.Create(CultureInfo.InvariantCulture, $"{scenario}\t{counter}\t{value}\n"));
    }
}
