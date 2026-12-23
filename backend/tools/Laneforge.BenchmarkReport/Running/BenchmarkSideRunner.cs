using Laneforge.BenchmarkReport.Abstraction.Running;
using Laneforge.BenchmarkReport.Reports;

namespace Laneforge.BenchmarkReport.Running;

[SingletonService]
internal sealed class BenchmarkSideRunner(ICommandRunner runner)
{
    public async Task RunAsync(BenchmarkSide side, string filter, string fixturesPath, CancellationToken cancellationToken)
    {
        var counters = Path.Combine(side.ArtifactsPath, CounterFile.FileName);
        if (File.Exists(counters))
        {
            File.Delete(counters);
        }

        Directory.CreateDirectory(side.ArtifactsPath);
        var environment = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [BenchmarkSide.FixturesVariable] = fixturesPath,
            [BenchmarkSide.ArtifactsVariable] = side.ArtifactsPath
        };
        string[] arguments = ["run", "-c", "Release", "--project", side.ProjectPath, "--", "--filter", filter, "--job", "medium", "--artifacts", side.ArtifactsPath];
        await runner.RunAsync("dotnet", arguments, Path.GetDirectoryName(side.ProjectPath) ?? ".", environment, cancellationToken);
    }
}
