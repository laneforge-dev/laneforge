using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Costs.Models;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.App.Costs.Records;

[SingletonService]
internal sealed class CostRecordFactory(TimeProvider time)
{
    public CostRecord? Record(IUnitOfWork work, AgentSessionRecord session, long sequence, UsageReported usage)
    {
        if (usage.Cost.TurnUsd is null && usage.Usage.InputTokens == 0 && usage.Usage.OutputTokens == 0)
        {
            return null;
        }

        var record = new CostRecord
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            RepositoryId = session.RepositoryId,
            LaneId = session.LaneId,
            AgentId = session.AgentId,
            EventSequence = sequence,
            Model = usage.Usage.Model,
            InputTokens = usage.Usage.InputTokens,
            CachedInputTokens = usage.Usage.CachedInputTokens,
            CacheWriteTokens = usage.Usage.CacheWriteTokens,
            CacheWriteLongTokens = usage.Usage.CacheWriteLongTokens,
            OutputTokens = usage.Usage.OutputTokens,
            ReasoningTokens = usage.Usage.ReasoningTokens,
            ContextTokens = usage.Usage.ContextTokens,
            ContextWindow = usage.Usage.ContextWindow,
            CostUsd = usage.Cost.TurnUsd,
            Source = usage.Cost.Source == AgentCostSource.Estimated ? CostSourceContract.Estimated : CostSourceContract.Reported,
            OccurredAt = usage.Usage.OccurredAt ?? time.GetUtcNow()
        };
        work.Store.CostRecords.Add(record);
        return record;
    }
}
