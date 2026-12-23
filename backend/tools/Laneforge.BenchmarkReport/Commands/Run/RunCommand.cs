using Laneforge.BenchmarkReport.Fixtures;
using Laneforge.BenchmarkReport.Paths;
using Laneforge.BenchmarkReport.Rendering;
using Laneforge.BenchmarkReport.Running;

namespace Laneforge.BenchmarkReport.Commands.Run;

[RegisterCommands]
internal sealed class RunCommand(
    IRepositoryRootLocator repository,
    IdleCheck idleCheck,
    BaselineWorktrees worktrees,
    BenchmarkSideRunner sides,
    ResultFileReport report,
    TerminalStreams streams)
{
    public const string DefaultBaselineReference = "bench/baseline";

    /// <summary>Run a benchmark class on the baseline and on the current code, then write its result file</summary>
    /// <param name="className">Benchmark class, for example AgentsHooksBenchmarks</param>
    /// <param name="baselineRef">Git reference that holds the baseline benchmarks</param>
    /// <param name="skipIdleCheck">Skip the CPU idle check before each side</param>
    /// <param name="cancellationToken">Stops the run</param>
    [Command("run")]
    public async Task RunAsync(
        [Argument] string className,
        string baselineRef = DefaultBaselineReference,
        bool skipIdleCheck = false,
        CancellationToken cancellationToken = default)
    {
        var paths = new RepositoryPaths(repository.Find());
        var seed = RunConditions.Read(paths.RunFile).Seed;
        if (!Directory.Exists(paths.Fixtures))
        {
            FixtureSet.Write(paths.Fixtures, seed);
        }

        var filter = $"*.{className}.*";
        await EnsureIdleAsync(skipIdleCheck, BenchmarkSide.Baseline, cancellationToken);
        await using (var worktree = await worktrees.CreateAsync(paths.Root, baselineRef, cancellationToken))
        {
            var baseline = new BenchmarkSide(BenchmarkSide.Baseline, Path.Combine(worktree.Path, RepositoryPaths.BaselineProject), paths.BaselineArtifacts);
            await sides.RunAsync(baseline, filter, paths.Fixtures, cancellationToken);
        }

        await EnsureIdleAsync(skipIdleCheck, BenchmarkSide.After, cancellationToken);
        var after = new BenchmarkSide(BenchmarkSide.After, Path.Combine(paths.Root, RepositoryPaths.AfterProject), paths.AfterArtifacts);
        await sides.RunAsync(after, filter, paths.Fixtures, cancellationToken);
        new RunConditions(seed, !skipIdleCheck).Write(paths.RunFile);
        var path = report.Write(paths, className);
        await streams.Output.WriteLineAsync(Path.GetRelativePath(paths.Root, path).AsMemory(), cancellationToken);
    }

    private Task EnsureIdleAsync(bool skip, string side, CancellationToken cancellationToken) =>
        skip ? Task.CompletedTask : idleCheck.EnsureIdleAsync(side, cancellationToken);
}
