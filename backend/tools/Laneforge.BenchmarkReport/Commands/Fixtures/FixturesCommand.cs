using Laneforge.BenchmarkReport.Fixtures;
using Laneforge.BenchmarkReport.Paths;
using Laneforge.BenchmarkReport.Running;

namespace Laneforge.BenchmarkReport.Commands.Fixtures;

[RegisterCommands]
internal sealed class FixturesCommand(IRepositoryRootLocator repository, TerminalStreams streams)
{
    /// <summary>Generate the benchmark fixtures that both sides read</summary>
    /// <param name="seed">Generator seed</param>
    /// <param name="cancellationToken">Cancels the output</param>
    [Command("fixtures")]
    public async Task RunAsync(int seed = FixtureGenerator.DefaultSeed, CancellationToken cancellationToken = default)
    {
        var paths = new RepositoryPaths(repository.Find());
        foreach (var path in FixtureSet.Write(paths.Fixtures, seed))
        {
            await streams.Output.WriteLineAsync(Path.GetRelativePath(paths.Root, path).AsMemory(), cancellationToken);
        }

        new RunConditions(seed, false).Write(paths.RunFile);
    }
}
