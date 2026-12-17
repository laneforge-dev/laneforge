namespace Laneforge.BenchmarkReport.Reports;

internal static class ScenarioJoin
{
    public static IReadOnlyList<JoinedScenario> Join(IReadOnlyList<ScenarioResult> before, IReadOnlyList<ScenarioResult> after, ScenarioManifest manifest)
    {
        var baseline = before.ToDictionary(result => result.Key);
        List<JoinedScenario> joined = [];
        List<string> errors = [];
        foreach (var result in after)
        {
            var newIn = manifest.NewInIssue(result.Key);
            if (baseline.Remove(result.Key, out var partner))
            {
                joined.Add(new JoinedScenario(result.Key, partner, result, null));
            }
            else if (newIn is not null)
            {
                joined.Add(new JoinedScenario(result.Key, null, result, newIn));
            }
            else
            {
                errors.Add($"missing baseline for {result.Key}");
            }
        }

        errors.AddRange(baseline.Keys.Select(key => $"missing after side for {key}"));
        if (errors.Count > 0)
        {
            throw new ReportException(string.Join(Environment.NewLine, errors));
        }

        return joined;
    }
}
