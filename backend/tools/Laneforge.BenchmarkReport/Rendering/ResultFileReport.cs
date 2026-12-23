using Laneforge.BenchmarkReport.Paths;
using Laneforge.BenchmarkReport.Reports;
using Laneforge.BenchmarkReport.Running;
using Laneforge.BenchmarkReport.Targets;

namespace Laneforge.BenchmarkReport.Rendering;

[SingletonService]
internal sealed class ResultFileReport
{
    public string Write(RepositoryPaths paths, string className)
    {
        var afterReport = NewestReport(paths.AfterArtifacts, className) ?? throw new ReportException($"no after report for {className}; run it first");
        var baselineReport = NewestReport(paths.BaselineArtifacts, className);
        var after = BenchmarkReportReader.ReadRun(afterReport);
        var before = baselineReport is null ? [] : BenchmarkReportReader.Read(baselineReport);
        var afterManifest = ScenarioManifest.Read(paths.AfterArtifacts);
        var beforeManifest = ScenarioManifest.Read(paths.BaselineArtifacts);
        var targets = TargetTable.Parse(File.ReadAllText(paths.Targets));
        var conditions = RunConditions.Read(paths.RunFile);
        var model = ResultFileBuilder.Build(className, after, before, afterManifest, beforeManifest, targets, conditions);
        var path = Path.Combine(paths.Results, ResultFileBuilder.ResultName(className) + ".md");
        Directory.CreateDirectory(paths.Results);
        var existing = File.Exists(path) ? File.ReadAllText(path) : null;
        File.WriteAllText(path, ResultFileWriter.Render(model, existing));
        return path;
    }

    private static string? NewestReport(string artifactsPath, string className)
    {
        var results = Path.Combine(artifactsPath, "results");
        return Directory.Exists(results)
            ? Directory.EnumerateFiles(results, $"*.{className}-report-full.json").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault()
            : null;
    }
}
