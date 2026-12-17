namespace Laneforge.BenchmarkReport.Running;

internal sealed record BenchmarkSide(string Name, string ProjectPath, string ArtifactsPath)
{
    public const string FixturesVariable = "LANEFORGE_BENCH_FIXTURES";
    public const string ArtifactsVariable = "LANEFORGE_BENCH_ARTIFACTS";

    public async Task<IReadOnlyList<string>> RunAsync(string filter, string fixturesPath, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(ArtifactsPath);
        var started = DateTime.UtcNow;
        var environment = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [FixturesVariable] = fixturesPath,
            [ArtifactsVariable] = ArtifactsPath
        };
        string[] arguments = ["run", "-c", "Release", "--project", ProjectPath, "--", "--filter", filter, "--job", "medium", "--artifacts", ArtifactsPath];
        await CommandRunner.RunAsync("dotnet", arguments, Path.GetDirectoryName(ProjectPath) ?? ".", environment, cancellationToken);
        var results = Path.Combine(ArtifactsPath, "results");
        return Directory.Exists(results)
            ? [.. Directory.EnumerateFiles(results, "*-report-full.json").Where(path => File.GetLastWriteTimeUtc(path) >= started)]
            : [];
    }
}
