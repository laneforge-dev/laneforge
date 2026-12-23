using System.Text;
using Laneforge.BenchmarkReport.Reports;
using Laneforge.BenchmarkReport.Running;
using Laneforge.BenchmarkReport.Targets;

namespace Laneforge.BenchmarkReport.Rendering;

internal static class ResultFileBuilder
{
    private const string BenchmarksSuffix = "Benchmarks";

    public static ResultFileModel Build(
        string className,
        BenchmarkRunReport after,
        IReadOnlyList<ScenarioResult> before,
        ScenarioManifest afterManifest,
        ScenarioManifest beforeManifest,
        TargetTable targets,
        RunConditions conditions)
    {
        var joined = ScenarioJoin.Join(before, after.Scenarios, afterManifest);
        List<string> missing = [];
        List<ResultRow> rows = [];
        foreach (var scenario in joined)
        {
            var target = targets.Find(scenario.Key);
            if (target is null)
            {
                missing.Add($"no target for {scenario.Key}");
                continue;
            }

            rows.Add(new ResultRow(scenario.Before, scenario.After, scenario.NewInIssue, target));
        }

        if (missing.Count > 0)
        {
            throw new ReportException(string.Join(Environment.NewLine, missing));
        }

        var manifest = afterManifest.Find(className);
        return new ResultFileModel(
            manifest?.Title ?? className,
            className,
            manifest,
            beforeManifest.Find(className),
            after.Machine,
            conditions.IdleCheckPassed,
            conditions.Seed,
            rows);
    }

    public static string ResultName(string className)
    {
        var name = className.EndsWith(BenchmarksSuffix, StringComparison.Ordinal) ? className[..^BenchmarksSuffix.Length] : className;
        var text = new StringBuilder();
        for (var index = 0; index < name.Length; index++)
        {
            if (char.IsUpper(name[index]) && index > 0)
            {
                text.Append('-');
            }

            text.Append(char.ToLowerInvariant(name[index]));
        }

        return text.ToString();
    }
}
