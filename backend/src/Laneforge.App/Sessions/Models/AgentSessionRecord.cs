using Laneforge.Agents.Models.Identity;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Models;

[StoreTable("agent_sessions")]
[StoreForeignKey(nameof(RepositoryId), typeof(RepositoryRecord), OnDelete = StoreDelete.Restrict)]
[StoreForeignKey(nameof(LaneId), typeof(LaneRecord), OnDelete = StoreDelete.Cascade)]
[StoreForeignKey(nameof(LaneDeletionId), typeof(LaneDeletionRecord), OnDelete = StoreDelete.SetNull)]
[StoreIndex(nameof(AgentId), nameof(ExternalSessionId), IsUnique = true, Filter = "external_session_id IS NOT NULL")]
[StoreIndex(nameof(RepositoryId))]
[StoreIndex(nameof(LaneId))]
[StoreIndex(nameof(UpdatedAt), nameof(Id), Name = "ix_agent_sessions_updated_at", Filter = "deleted_at IS NULL")]
internal sealed class AgentSessionRecord
{
    [StoreKey]
    public Guid Id { get; set; }

    public AgentSessionKindContract Kind { get; set; }

    public AgentId AgentId { get; set; }

    public Guid RepositoryId { get; set; }

    public Guid LaneId { get; set; }

    public string? ExternalSessionId { get; set; }

    public string Cwd { get; set; } = "";

    public string? Mode { get; set; }

    public AgentSessionStatusContract Status { get; set; }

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

    public string? PendingVerificationToolUseId { get; set; }

    public string? PendingVerificationCommand { get; set; }

    public long? LastTextSequence { get; set; }

    public long? LastResponseSequence { get; set; }

    public long? ReviewedSequence { get; set; }

    public DateTimeOffset? CostsBookedUntil { get; set => field = value?.ToUniversalTime(); }

    public Guid? LaneDeletionId { get; set; }

    public DateTimeOffset? DeletedAt { get; set => field = value?.ToUniversalTime(); }
}
