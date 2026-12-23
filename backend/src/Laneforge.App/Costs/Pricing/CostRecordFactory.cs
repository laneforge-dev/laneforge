using Laneforge.Agents.Models.Events;
using Laneforge.App.Costs.Models;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Mappers;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Costs.Pricing;

[SingletonService]
internal sealed class CostRecordFactory(TimeProvider timeProvider)
{
    public CostRecord? Create(AgentSessionRecord session, long eventSequence, UsageReported pricedUsage)
    {
        var usage = pricedUsage.Usage;
        var cost = pricedUsage.Cost.TurnUsd;
        if (cost is null && !HasTokens(usage))
        {
            return null;
        }

        return new CostRecord
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            RepositoryId = session.RepositoryId,
            LaneId = session.LaneId,
            AgentId = session.AgentId,
            EventSequence = eventSequence,
            Model = usage.Model,
            InputTokens = usage.InputTokens,
            CachedInputTokens = usage.CachedInputTokens,
            CacheWriteTokens = usage.CacheWriteTokens,
            CacheWriteLongTokens = usage.CacheWriteLongTokens,
            OutputTokens = usage.OutputTokens,
            ReasoningTokens = usage.ReasoningTokens,
            ContextTokens = usage.ContextTokens,
            ContextWindow = usage.ContextWindow,
            CostUsd = cost,
            CostSource = cost is null ? null : Mapper.Map(pricedUsage.Cost.Source),
            OccurredAt = (usage.OccurredAt ?? timeProvider.GetUtcNow()).ToUniversalTime()
        };
    }

    private static bool HasTokens(AgentUsage usage) =>
        usage.InputTokens != 0
        || usage.CachedInputTokens != 0
        || usage.CacheWriteTokens != 0
        || usage.OutputTokens != 0
        || usage.ReasoningTokens != 0;
}
