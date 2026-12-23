using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;

if (args.Contains(Laneforge.Benchmarks.Git.GitProcessCounts.Argument, StringComparer.Ordinal))
{
    await Laneforge.Benchmarks.Git.GitProcessCounts.RunAsync();
    return;
}

var local = args.Contains("--local", StringComparer.Ordinal);
var arguments = args.Where(argument => argument != "--local").ToArray();
var artifactsIndex = Array.IndexOf(arguments, "--artifacts");
var artifactsPath = artifactsIndex >= 0 && artifactsIndex + 1 < arguments.Length
    ? arguments[artifactsIndex + 1]
    : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "benchmarks", "artifacts", "after"));
Laneforge.Benchmarks.ScenarioManifestWriter.Write(artifactsPath);
var config = DefaultConfig.Instance.WithArtifactsPath(artifactsPath);
if (local)
{
    config = config.AddJob(Job.ShortRun);
}

BenchmarkSwitcher.FromAssembly(typeof(Laneforge.Benchmarks.BenchmarkBase).Assembly).Run(arguments, config);
