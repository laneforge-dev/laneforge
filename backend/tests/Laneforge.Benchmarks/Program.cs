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
var artifactsPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "benchmarks");
var config = DefaultConfig.Instance.WithArtifactsPath(Path.GetFullPath(artifactsPath));
if (local)
{
    config = config.AddJob(Job.ShortRun);
}

BenchmarkSwitcher.FromAssembly(typeof(Laneforge.Benchmarks.BenchmarkBase).Assembly).Run(arguments, config);
