using Laneforge.BenchmarkReport.Reports;

namespace Laneforge.BenchmarkReport.Paths;

internal sealed record RepositoryPaths(string Root)
{
    public const string BaselineProject = "backend/tests/Laneforge.Benchmarks.Baseline/Laneforge.Benchmarks.Baseline.csproj";
    public const string AfterProject = "backend/tests/Laneforge.Benchmarks/Laneforge.Benchmarks.csproj";

    public string Benchmarks => Path.Combine(Root, "backend", "benchmarks");

    public string Fixtures => Path.Combine(Benchmarks, "fixtures");

    public string Results => Path.Combine(Benchmarks, "results");

    public string Targets => Path.Combine(Benchmarks, "targets.md");

    public string Artifacts => Path.Combine(Benchmarks, "artifacts");

    public string AfterArtifacts => Path.Combine(Artifacts, "after");

    public string BaselineArtifacts => Path.Combine(Artifacts, "baseline");

    public string RunFile => Path.Combine(Artifacts, "run.txt");

    public static RepositoryPaths Find(string start)
    {
        for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "backend", "Laneforge.slnx")))
            {
                return new RepositoryPaths(directory.FullName);
            }
        }

        throw new ReportException($"no Laneforge repository above {start}");
    }
}
