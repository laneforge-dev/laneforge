namespace Laneforge.Core.Store.Models;

internal sealed record LaneDeletion
{
    public LaneDeletion()
    {
    }

    public LaneDeletion(
        Guid id,
        Guid repositoryId,
        string laneId,
        string? worktreePath,
        string? branch,
        bool removeWorktree,
        bool removeAgentFiles,
        DateTimeOffset requestedAt)
    {
        Id = id;
        RepositoryId = repositoryId;
        LaneId = laneId;
        WorktreePath = worktreePath;
        Branch = branch;
        RemoveWorktree = removeWorktree;
        RemoveAgentFiles = removeAgentFiles;
        RequestedAt = requestedAt;
    }

    public Guid Id { get; set; }

    public Guid RepositoryId { get; set; }

    public string LaneId { get; set; } = "";

    public string? WorktreePath { get; set; }

    public string? Branch { get; set; }

    public bool RemoveWorktree { get; set; }

    public bool RemoveAgentFiles { get; set; }

    public DateTimeOffset RequestedAt { get; set => field = value.ToUniversalTime(); }
}
