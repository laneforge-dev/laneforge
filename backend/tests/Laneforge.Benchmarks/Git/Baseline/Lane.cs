namespace Laneforge.Benchmarks.Git.Baseline;

internal sealed record Lane(string Id, string Name, IReadOnlyList<ChangedFile> ChangedFiles, IReadOnlyDictionary<string, GitFileDiff> Diffs);
