using System.Globalization;
using Laneforge.BenchmarkReport.Fixtures;
using Laneforge.BenchmarkReport.Paths;
using Laneforge.BenchmarkReport.Running;

namespace Laneforge.BenchmarkReport.Commands;

internal static class RunCommand
{
    public const string DefaultBaselineReference = "bench/baseline";

    public static async Task<int> RunAsync(RepositoryPaths paths, string className, string baselineReference, bool skipIdleCheck, CancellationToken cancellationToken)
    {
        var seed = RunConditions.Read(paths.RunFile).Seed;
        if (!Directory.Exists(paths.Fixtures))
        {
            FixtureGenerator.Write(paths.Fixtures, seed);
            GitFixtureWriter.Write(paths.Fixtures, seed);
        }

        var filter = $"*.{className}.*";
        if (!await IdleAsync(skipIdleCheck, "baseline", cancellationToken))
        {
            return IdleCheck.ExitCode;
        }

        await using (var worktree = await BaselineWorktree.CreateAsync(paths.Root, baselineReference, cancellationToken))
        {
            var baseline = new BenchmarkSide("baseline", Path.Combine(worktree.Path, RepositoryPaths.BaselineProject), paths.BaselineArtifacts);
            ClearCounters(paths.BaselineArtifacts);
            await baseline.RunAsync(filter, paths.Fixtures, cancellationToken);
        }

        if (!await IdleAsync(skipIdleCheck, "after", cancellationToken))
        {
            return IdleCheck.ExitCode;
        }

        var after = new BenchmarkSide("after", Path.Combine(paths.Root, RepositoryPaths.AfterProject), paths.AfterArtifacts);
        ClearCounters(paths.AfterArtifacts);
        await after.RunAsync(filter, paths.Fixtures, cancellationToken);
        new RunConditions(seed, !skipIdleCheck).Write(paths.RunFile);
        return ReportCommand.Run(paths, className);
    }

    private static async Task<bool> IdleAsync(bool skip, string side, CancellationToken cancellationToken)
    {
        if (skip)
        {
            return true;
        }

        var load = await IdleCheck.SampleAsync(TimeSpan.FromSeconds(2), cancellationToken);
        if (load <= IdleCheck.MaxLoad)
        {
            return true;
        }

        Console.Error.WriteLine(string.Create(CultureInfo.InvariantCulture, $"CPU load {load:P0} before the {side} side is above {IdleCheck.MaxLoad:P0}; stopped."));
        return false;
    }

    private static void ClearCounters(string artifactsPath)
    {
        var path = Path.Combine(artifactsPath, Reports.CounterFile.FileName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
