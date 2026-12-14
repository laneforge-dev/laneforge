namespace Laneforge.Benchmarks.Git.Baseline;

internal sealed record OverlapLane(string Id, string Name, FileChangeKind ChangeKind, bool Committed, bool Uncommitted);
