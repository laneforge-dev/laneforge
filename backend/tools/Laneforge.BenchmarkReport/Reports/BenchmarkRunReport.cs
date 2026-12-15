namespace Laneforge.BenchmarkReport.Reports;

internal sealed record BenchmarkRunReport(MachineInfo Machine, IReadOnlyList<ScenarioResult> Scenarios);
