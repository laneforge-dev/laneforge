using Laneforge.BenchmarkReport.Reports;

namespace Laneforge.BenchmarkReport.Rendering;

internal sealed record ResultFileModel(
    string Title,
    string Class,
    ClassManifest? After,
    ClassManifest? Before,
    MachineInfo Machine,
    bool IdleCheckPassed,
    int Seed,
    IReadOnlyList<ResultRow> Rows)
{
    public bool CurrentOnly => Rows.All(row => row.Before is null);

    public IReadOnlyList<string> CounterNames =>
        [.. Rows.SelectMany(row => row.After.Counters.Keys.Concat(row.Before?.Counters.Keys ?? [])).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

    public ResultRow Worst => Rows.MaxBy(row => row.TargetShare) ?? throw new ReportException($"no results for {Class}");
}
