namespace Laneforge.Benchmarks.Git.Baseline;

internal sealed record ChangedFile(string Path, FileChangeKind ChangeKind, bool Committed, bool Uncommitted);
