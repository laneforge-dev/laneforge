using Laneforge.Agents.Models.Identity;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Models;

[StoreTable("agent_sessions")]
internal sealed class AgentSessionRecord
{
    public Guid Id { get; set; }

    public AgentSessionKindContract Kind { get; set; }

    [StoreIndex(With = [nameof(ExternalSessionId)], IsUnique = true)]
    public AgentId AgentId { get; set; }

    [StoreForeignKey(typeof(RepositoryRecord), OnDelete = StoreDelete.Restrict)]
    [StoreIndex]
    public Guid RepositoryId { get; set; }

    [StoreForeignKey(typeof(LaneRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex]
    public Guid LaneId { get; set; }

    public string? ExternalSessionId { get; set; }

    public string Cwd { get; set; } = "";

    public string? Mode { get; set; }

    public string? Model { get; set; }

    public string? Effort { get; set; }

    public AgentRunPurposeContract? RunPurpose { get; set; }

    public AgentSessionStatusContract Status { get; set; }

    public string? Title { get; set; }

    public double? TotalCostUsd { get; set; }

    public double? EarlierCostUsd { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    [StoreIndex(With = [nameof(Id)], Name = "ix_agent_sessions_updated_at", Filter = "{DeletedAt} IS NULL")]
    public DateTimeOffset UpdatedAt { get; set; }

    public bool CostEstimated { get; set; }

    public long Revision { get; set; }

    public DateTimeOffset? ArchivedAt { get; set; }

    public string? LastVerificationCommand { get; set; }

    public bool? LastVerificationPassed { get; set; }

    public DateTimeOffset? LastVerificationAt { get; set; }

    public string? PendingVerificationToolUseId { get; set; }

    public string? PendingVerificationCommand { get; set; }

    public long? LastTextSequence { get; set; }

    public long? LastResponseSequence { get; set; }

    public long? ReviewedSequence { get; set; }

    public DateTimeOffset? CostsBookedUntil { get; set; }

    [StoreForeignKey(typeof(LaneDeletionRecord), OnDelete = StoreDelete.SetNull)]
    [StoreIndex]
    public Guid? LaneDeletionId { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
}
