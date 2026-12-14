namespace Laneforge.Benchmarks.Git.Baseline;

internal sealed record GitWorktree(string Path, string HeadCommit, string? Branch, bool IsMain, bool IsBare, bool IsPrunable);
