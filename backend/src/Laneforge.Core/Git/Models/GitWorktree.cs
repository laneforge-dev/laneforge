namespace Laneforge.Core.Git.Models;

internal sealed record GitWorktree(
    string Path,
    string HeadCommit,
    string? Branch,
    bool IsMain,
    bool IsBare,
    bool IsPrunable);
