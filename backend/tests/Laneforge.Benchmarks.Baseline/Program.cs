using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Running;

var artifactsIndex = Array.IndexOf(args, "--artifacts");
var artifactsPath = artifactsIndex >= 0 && artifactsIndex + 1 < args.Length
    ? args[artifactsIndex + 1]
    : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "benchmarks", "artifacts", "baseline"));
Laneforge.Benchmarks.Baseline.ScenarioManifestWriter.Write(artifactsPath);
BenchmarkSwitcher.FromAssembly(typeof(Laneforge.Benchmarks.Baseline.BenchmarkBase).Assembly).Run(args, DefaultConfig.Instance.WithArtifactsPath(artifactsPath));
