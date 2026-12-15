using Laneforge.BenchmarkReport.Fixtures;
using Laneforge.BenchmarkReport.Paths;

namespace Laneforge.BenchmarkReport.Commands;

internal static class FixturesCommand
{
    public static int Run(RepositoryPaths paths, int seed)
    {
        foreach (var path in FixtureGenerator.Write(paths.Fixtures, seed).Concat(GitFixtureWriter.Write(paths.Fixtures, seed)))
        {
            Console.WriteLine(Path.GetRelativePath(paths.Root, path));
        }

        new RunConditions(seed, false).Write(paths.RunFile);
        return 0;
    }
}
