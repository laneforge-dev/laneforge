using System.Globalization;

namespace Laneforge.BenchmarkReport.Reports;

internal static class CounterFile
{
    public const string FileName = "counters.tsv";

    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> ReadNextTo(string reportPath)
    {
        var resultsDirectory = Path.GetDirectoryName(reportPath) ?? "";
        var artifactsDirectory = Path.GetDirectoryName(resultsDirectory) ?? "";
        var path = Path.Combine(artifactsDirectory, FileName);
        return File.Exists(path) ? Parse(File.ReadAllLines(path)) : Empty();
    }

    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> Parse(IEnumerable<string> lines)
    {
        Dictionary<string, Dictionary<string, double>> counters = new(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            var parts = line.Split('\t');
            if (parts.Length != 3 || !double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                continue;
            }

            if (!counters.TryGetValue(parts[0], out var scenario))
            {
                scenario = new Dictionary<string, double>(StringComparer.Ordinal);
                counters[parts[0]] = scenario;
            }

            scenario[parts[1]] = value;
        }

        return counters.ToDictionary(pair => pair.Key, pair => (IReadOnlyDictionary<string, double>)pair.Value, StringComparer.Ordinal);
    }

    private static Dictionary<string, IReadOnlyDictionary<string, double>> Empty() => new(StringComparer.Ordinal);
}
