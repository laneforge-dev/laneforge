namespace Laneforge.Git.Parsing;

internal sealed class WorktreeBlock
{
    public string? Path { get; set; }

    public string Head { get; set; } = string.Empty;

    public string? Branch { get; set; }

    public bool Bare { get; set; }

    public bool Prunable { get; set; }

    public bool Locked { get; set; }

    public string? LockReason { get; set; }

    public void FlushTo(List<GitWorktree> worktrees)
    {
        if (Path is not null)
        {
            worktrees.Add(new GitWorktree(Path, Head, Branch, worktrees.Count == 0, Bare, Prunable, Locked, LockReason));
        }

        Path = null;
        Head = string.Empty;
        Branch = null;
        Bare = false;
        Prunable = false;
        Locked = false;
        LockReason = null;
    }
}
