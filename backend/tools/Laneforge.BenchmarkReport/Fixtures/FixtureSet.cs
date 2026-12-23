namespace Laneforge.BenchmarkReport.Fixtures;

internal static class FixtureSet
{
    public static IReadOnlyList<string> Write(string root, int seed) =>
        [.. FixtureGenerator.Write(root, seed), .. GitFixtureWriter.Write(root, seed)];
}
