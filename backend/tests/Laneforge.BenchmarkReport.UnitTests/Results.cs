using Laneforge.BenchmarkReport.Reports;

namespace Laneforge.BenchmarkReport.UnitTests;

internal static class Results
{
    public static ScenarioResult Of(string className, string method, double nanoseconds, long allocated = 0, string parameters = "") =>
        new(new ScenarioKey(className, method, parameters), nanoseconds, allocated, new Dictionary<string, double>(StringComparer.Ordinal));

    public static ClassManifest Manifest(string className, int? newInIssue = null, IReadOnlyDictionary<string, int>? newMethods = null) =>
        new(className, "Sample", "Sample.Run", 86, "69/86-s-sessions-live", "sample input", newInIssue, newMethods ?? new Dictionary<string, int>(StringComparer.Ordinal));
}
