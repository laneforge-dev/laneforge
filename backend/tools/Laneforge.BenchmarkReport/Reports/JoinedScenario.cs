namespace Laneforge.BenchmarkReport.Reports;

internal sealed record JoinedScenario(ScenarioKey Key, ScenarioResult? Before, ScenarioResult After, int? NewInIssue);
