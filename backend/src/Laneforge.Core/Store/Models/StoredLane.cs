using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[StoreTable("lanes")]
[StoreForeignKey(nameof(RepositoryId), typeof(StoredRepository), OnDelete = StoreDelete.Cascade)]
[StoreIndex(nameof(RepositoryId), nameof(Name), IsUnique = true)]
internal sealed record StoredLane
{
    public StoredLane()
    {
    }

    public StoredLane(
        Guid id,
        Guid repositoryId,
        string name,
        string branch,
        string worktreePath,
        DateTimeOffset createdAt,
        string? forkCommit = null,
        string? lastHeadCommit = null)
    {
        Id = id;
        RepositoryId = repositoryId;
        Name = name;
        Branch = branch;
        WorktreePath = worktreePath;
        CreatedAt = createdAt;
        ForkCommit = forkCommit;
        LastHeadCommit = lastHeadCommit;
    }

    [StoreKey]
    public Guid Id { get; set; }

    public Guid RepositoryId { get; set; }

    public string Name { get; set; } = "";

    public string Branch { get; set; } = "";

    public string WorktreePath { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }

    public string? ForkCommit { get; set; }

    public string? LastHeadCommit { get; set; }

    public DateTimeOffset? MergedAt { get; set => field = value?.ToUniversalTime(); }

    public DateTimeOffset? ArchivedAt { get; set => field = value?.ToUniversalTime(); }
}
