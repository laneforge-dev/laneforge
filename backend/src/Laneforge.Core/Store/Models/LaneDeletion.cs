using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[StoreTable("lane_deletions")]
[StoreForeignKey(nameof(RepositoryId), typeof(StoredRepository), OnDelete = StoreDelete.Cascade)]
[StoreIndex(nameof(RepositoryId), nameof(LaneId), IsUnique = true)]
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

    [StoreKey]
    public Guid Id { get; set; }

    public Guid RepositoryId { get; set; }

    public string LaneId { get; set; } = "";

    public string? WorktreePath { get; set; }

    public string? Branch { get; set; }

    [StoreDefault("0")]
    public bool RemoveWorktree { get; set; }

    [StoreDefault("0")]
    public bool RemoveAgentFiles { get; set; }

    public DateTimeOffset RequestedAt { get; set => field = value.ToUniversalTime(); }
}
