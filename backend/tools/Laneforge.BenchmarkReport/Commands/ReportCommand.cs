using Laneforge.BenchmarkReport.Paths;
using Laneforge.BenchmarkReport.Rendering;
using Laneforge.BenchmarkReport.Reports;
using Laneforge.BenchmarkReport.Targets;

namespace Laneforge.BenchmarkReport.Commands;

internal static class ReportCommand
{
    public static int Run(RepositoryPaths paths, string className)
    {
        var afterReport = NewestReport(paths.AfterArtifacts, className) ?? throw new ReportException($"no after report for {className}; run it first");
        var baselineReport = NewestReport(paths.BaselineArtifacts, className);
        var after = BenchmarkReportReader.ReadRun(afterReport);
        var before = baselineReport is null ? [] : BenchmarkReportReader.Read(baselineReport);
        var afterManifest = ScenarioManifest.Read(paths.AfterArtifacts);
        var beforeManifest = ScenarioManifest.Read(paths.BaselineArtifacts);
        var targets = TargetTable.Parse(File.ReadAllText(paths.Targets));
        var conditions = RunConditions.Read(paths.RunFile);
        var model = Build(className, after, before, afterManifest, beforeManifest, targets, conditions);
        var path = Path.Combine(paths.Results, ResultName(className) + ".md");
        Directory.CreateDirectory(paths.Results);
        var existing = File.Exists(path) ? File.ReadAllText(path) : null;
        File.WriteAllText(path, ResultFileWriter.Render(model, existing));
        Console.WriteLine(Path.GetRelativePath(paths.Root, path));
        return 0;
    }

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
        var name = className.EndsWith("Benchmarks", StringComparison.Ordinal) ? className[..^"Benchmarks".Length] : className;
        var text = new System.Text.StringBuilder();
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

    private static string? NewestReport(string artifactsPath, string className)
    {
        var results = Path.Combine(artifactsPath, "results");
        return Directory.Exists(results)
            ? Directory.EnumerateFiles(results, $"*.{className}-report-full.json").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault()
            : null;
    }
}
