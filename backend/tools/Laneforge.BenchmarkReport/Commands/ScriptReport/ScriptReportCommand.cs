using Laneforge.BenchmarkReport.Paths;
using Laneforge.BenchmarkReport.Reports;
using Laneforge.BenchmarkReport.Scripts;

namespace Laneforge.BenchmarkReport.Commands.ScriptReport;

[RegisterCommands]
internal sealed class ScriptReportCommand(IRepositoryRootLocator repository, TerminalStreams streams)
{
    /// <summary>Write one side of a script measurement into a result file</summary>
    /// <param name="measurement">Measurement file written by a scripts/measure-* script</param>
    /// <param name="side">Side of the measurement: before or after</param>
    /// <param name="output">Result file to create or update</param>
    /// <param name="cancellationToken">Cancels the output</param>
    [Command("script-report")]
    public async Task RunAsync([Argument] string measurement, [Argument] string side, [Argument] string output, CancellationToken cancellationToken = default)
    {
        var paths = new RepositoryPaths(repository.Find());
        var measured = ScriptMeasurement.Parse(File.ReadAllText(measurement));
        var targets = ScriptTargets.Parse(File.ReadAllText(paths.Targets));
        var outputPath = Path.GetFullPath(output);
        var existing = File.Exists(outputPath) ? File.ReadAllText(outputPath) : null;
        var rendered = ScriptReportWriter.Render(measured, Side(side), targets, existing);
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        File.WriteAllText(outputPath, rendered);
        await streams.Output.WriteLineAsync(outputPath.AsMemory(), cancellationToken);
    }

    private static ScriptSide Side(string side) => side switch
    {
        "before" => ScriptSide.Before,
        "after" => ScriptSide.After,
        _ => throw new ReportException($"'{side}' is not before or after")
    };
}
