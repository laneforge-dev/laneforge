using Laneforge.Agents.Models.Identity;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.App.Costs.Models;

[StoreTable("cost_records")]
[StoreForeignKey(nameof(SessionId), typeof(AgentSessionRecord), OnDelete = StoreDelete.Restrict)]
[StoreForeignKey(nameof(RepositoryId), typeof(RepositoryRecord), OnDelete = StoreDelete.Restrict)]
[StoreForeignKey(nameof(LaneId), typeof(LaneRecord), OnDelete = StoreDelete.Restrict)]
[StoreIndex(nameof(SessionId), nameof(EventSequence), IsUnique = true)]
[StoreIndex(nameof(OccurredAt))]
[StoreIndex(nameof(SessionId))]
[StoreIndex(nameof(LaneId), nameof(OccurredAt))]
internal sealed class CostRecord
{
    [StoreKey]
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public Guid RepositoryId { get; set; }

    public Guid LaneId { get; set; }

    public AgentId AgentId { get; set; }

    public long EventSequence { get; set; }

    public string? Model { get; set; }

    public long InputTokens { get; set; }

    public long CachedInputTokens { get; set; }

    public long CacheWriteTokens { get; set; }

    public long CacheWriteLongTokens { get; set; }

    public long OutputTokens { get; set; }

    public long ReasoningTokens { get; set; }

    public long? ContextTokens { get; set; }

    public long? ContextWindow { get; set; }

    public double? CostUsd { get; set; }

    [StoreColumn("cost_source")]
    public CostSourceContract? Source { get; set; }

    public DateTimeOffset OccurredAt { get; set => field = value.ToUniversalTime(); }
}
