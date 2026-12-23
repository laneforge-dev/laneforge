using Laneforge.Agents.Models.Identity;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Costs.Models;

[StoreTable("cost_records")]
internal sealed class CostRecord
{
    public Guid Id { get; set; }

    [StoreForeignKey(typeof(AgentSessionRecord), OnDelete = StoreDelete.Restrict)]
    [StoreIndex(With = [nameof(EventSequence)], IsUnique = true)]
    public Guid SessionId { get; set; }

    [StoreForeignKey(typeof(RepositoryRecord), OnDelete = StoreDelete.Restrict)]
    [StoreIndex]
    public Guid RepositoryId { get; set; }

    [StoreForeignKey(typeof(LaneRecord), OnDelete = StoreDelete.Restrict)]
    [StoreIndex(With = [nameof(OccurredAt)])]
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

    public CostSourceContract? CostSource { get; set; }

    [StoreIndex]
    public DateTimeOffset OccurredAt { get; set; }
}
