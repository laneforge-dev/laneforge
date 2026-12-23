namespace Laneforge.Git.Models.Repositories;

public sealed record GitWorktree(string Path, string HeadCommit, string? Branch, bool IsMain, bool IsBare, bool IsPrunable, bool IsLocked, string? LockReason);
