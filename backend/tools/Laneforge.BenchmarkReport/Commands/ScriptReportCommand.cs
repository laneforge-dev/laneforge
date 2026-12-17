using Laneforge.BenchmarkReport.Paths;
using Laneforge.BenchmarkReport.Reports;
using Laneforge.BenchmarkReport.Scripts;

namespace Laneforge.BenchmarkReport.Commands;

internal static class ScriptReportCommand
{
    public static int Run(RepositoryPaths paths, string measurementFile, string side, string outputFile)
    {
        var measurement = ScriptMeasurement.Parse(File.ReadAllText(measurementFile));
        var targets = ScriptTargets.Parse(File.ReadAllText(paths.Targets));
        var output = Path.GetFullPath(outputFile);
        var existing = File.Exists(output) ? File.ReadAllText(output) : null;
        var rendered = ScriptReportWriter.Render(measurement, Side(side), targets, existing);
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        File.WriteAllText(output, rendered);
        Console.WriteLine(output);
        return 0;
    }

    private static ScriptSide Side(string side) => side switch
    {
        "before" => ScriptSide.Before,
        "after" => ScriptSide.After,
        _ => throw new ReportException($"'{side}' is not before or after")
    };
}
