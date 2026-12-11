namespace Laneforge.Core.Store.Models;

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

    public bool CostEstimated { get; set; }

    public bool ConciseResponses { get; set; }

    public bool CompactCommandOutput { get; set; }

    public long Revision { get; set; }

    public DateTimeOffset? ArchivedAt { get; set => field = value?.ToUniversalTime(); }

    public string? LastVerificationCommand { get; set; }

    public bool? LastVerificationPassed { get; set; }

    public DateTimeOffset? LastVerificationAt { get; set => field = value?.ToUniversalTime(); }

    public long? LastResponseSequence { get; set; }

    public long? ReviewedSequence { get; set; }

    public Guid? LaneDeletionId { get; set; }
}
