using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;

var local = args.Contains("--local", StringComparer.Ordinal);
var arguments = args.Where(argument => argument != "--local").ToArray();
var artifactsPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "benchmarks");
var config = DefaultConfig.Instance.WithArtifactsPath(Path.GetFullPath(artifactsPath));
if (local)
{
    config = config.AddJob(Job.ShortRun);
}

BenchmarkSwitcher.FromAssembly(typeof(Laneforge.Benchmarks.BenchmarkBase).Assembly).Run(arguments, config);
