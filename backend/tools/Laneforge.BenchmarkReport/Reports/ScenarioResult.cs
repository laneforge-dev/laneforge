namespace Laneforge.BenchmarkReport.Reports;

internal sealed record ScenarioResult(ScenarioKey Key, double MedianNanoseconds, long AllocatedBytes, IReadOnlyDictionary<string, double> Counters);
