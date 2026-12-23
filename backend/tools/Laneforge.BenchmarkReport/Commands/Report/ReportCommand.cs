using Laneforge.BenchmarkReport.Paths;
using Laneforge.BenchmarkReport.Rendering;

namespace Laneforge.BenchmarkReport.Commands.Report;

[RegisterCommands]
internal sealed class ReportCommand(IRepositoryRootLocator repository, ResultFileReport report, TerminalStreams streams)
{
    /// <summary>Rewrite the result file of a benchmark class from its newest artifacts</summary>
    /// <param name="className">Benchmark class, for example AgentsHooksBenchmarks</param>
    /// <param name="cancellationToken">Cancels the output</param>
    [Command("report")]
    public async Task RunAsync([Argument] string className, CancellationToken cancellationToken = default)
    {
        var paths = new RepositoryPaths(repository.Find());
        var path = report.Write(paths, className);
        await streams.Output.WriteLineAsync(Path.GetRelativePath(paths.Root, path).AsMemory(), cancellationToken);
    }
}
