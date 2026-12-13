using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[StoreTable("agent_sessions")]
[StoreForeignKey(nameof(RepositoryId), typeof(StoredRepository), OnDelete = StoreDelete.SetNull)]
[StoreForeignKey(nameof(LaneId), typeof(StoredLane), OnDelete = StoreDelete.SetNull)]
[StoreForeignKey(nameof(LaneDeletionId), typeof(LaneDeletion), OnDelete = StoreDelete.SetNull)]
[StoreIndex(nameof(Vendor), nameof(ExternalSessionId), IsUnique = true)]
[StoreIndex(nameof(RepositoryId))]
[StoreIndex(nameof(LaneId))]
internal sealed record AgentSession
{
    public AgentSession()
    {
    }

    public AgentSession(
        Guid id,
        AgentSessionKind kind,
        AgentVendor vendor,
        Guid? repositoryId,
        Guid? laneId,
        string? externalSessionId,
        string cwd,
        string? mode,
        AgentSessionStatus status,
        string? title,
        double? totalCostUsd,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt,
        bool costEstimated = false,
        bool conciseResponses = false,
        bool compactCommandOutput = false)
    {
        Id = id;
        Kind = kind;
        Vendor = vendor;
        RepositoryId = repositoryId;
        LaneId = laneId;
        ExternalSessionId = externalSessionId;
        Cwd = cwd;
        Mode = mode;
        Status = status;
        Title = title;
        TotalCostUsd = totalCostUsd;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
        CostEstimated = costEstimated;
        ConciseResponses = conciseResponses;
        CompactCommandOutput = compactCommandOutput;
    }

    [StoreKey]
    public Guid Id { get; set; }

    public AgentSessionKind Kind { get; set; }

    public AgentVendor Vendor { get; set; }

    public Guid? RepositoryId { get; set; }

    public Guid? LaneId { get; set; }

    public string? ExternalSessionId { get; set; }

    public string Cwd { get; set; } = "";

    public string? Mode { get; set; }

    public AgentSessionStatus Status { get; set; }

    public string? Title { get; set; }

    public double? TotalCostUsd { get; set; }

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }

    public DateTimeOffset UpdatedAt { get; set => field = value.ToUniversalTime(); }

    [StoreDefault("0")]
    public bool CostEstimated { get; set; }

    [StoreDefault("0")]
    public bool ConciseResponses { get; set; }

    [StoreDefault("0")]
    public bool CompactCommandOutput { get; set; }

    public DateTimeOffset? ArchivedAt { get; set => field = value?.ToUniversalTime(); }

    public string? LastVerificationCommand { get; set; }

    public bool? LastVerificationPassed { get; set; }

    public DateTimeOffset? LastVerificationAt { get; set => field = value?.ToUniversalTime(); }

    [StoreDefault("0")]
    public long Revision { get; set; }

    public long? LastResponseSequence { get; set; }

    public long? ReviewedSequence { get; set; }

    public Guid? LaneDeletionId { get; set; }
}
