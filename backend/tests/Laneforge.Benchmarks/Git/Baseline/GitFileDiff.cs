namespace Laneforge.Benchmarks.Git.Baseline;

internal sealed record GitFileDiff(string Path, int Additions, int Deletions, IReadOnlyList<GitLineRange> Hunks, bool IsBinary);
