using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.PendingInputs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Costs.Budgets;
using Laneforge.App.Costs.Pricing;
using Laneforge.App.Mappers;
using Laneforge.App.Media;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.PendingInputs;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Events;

[ScopedService]
internal sealed class AgentEventApplier(
    IUnitOfWorkFactory unitOfWork,
    PendingInputCoordinator pendingInputs,
    AgentEventPricer pricer,
    CostRecordFactory costs,
    AgentEventMedia media,
    SessionViews views,
    TimeProvider time)
{
    public async Task<AppliedEffects> ApplyLiveAsync(LiveSession live, IReadOnlyList<AgentEvent> events, CancellationToken cancellationToken)
    {
        var preparedMedia = await media.PrepareAsync(events, cancellationToken);
        await using var work = unitOfWork.Begin();
        var session = await work.Store.AgentSessions.GetRequiredAsync(live.SessionId, cancellationToken);
        var effects = await ApplyAsync(work, session, events, preparedMedia, live, publishEach: true, cancellationToken);
        await work.CommitAsync(cancellationToken);
        return effects;
    }

    public async Task<AppliedEffects> ApplyAsync(IUnitOfWork work, AgentSessionRecord session, IReadOnlyList<AgentEvent> events, LiveSession? live, bool publishEach, CancellationToken cancellationToken)
    {
        var preparedMedia = await media.PrepareAsync(events, cancellationToken);
        return await ApplyAsync(work, session, events, preparedMedia, live, publishEach, cancellationToken);
    }

    public async Task<AppliedEffects> ApplyAsync(IUnitOfWork work, AgentSessionRecord session, IReadOnlyList<AgentEvent> events, PreparedEventMedia preparedMedia, LiveSession? live, bool publishEach, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var next = await work.Store.NextEventSequenceAsync(session.Id, cancellationToken);
        var mediaBatch = await media.BeginAsync(work, session, preparedMedia, cancellationToken);
        var costBefore = session.TotalCostUsd ?? 0;
        var spent = 0d;
        var effects = AppliedEffects.None(session);
        for (var index = 0; index < events.Count; index++)
        {
            var agentEvent = events[index];
            switch (agentEvent)
            {
                case StatusChanged { Status: AgentStatus.Stopped } when live is { IsEnding: true }:
                    continue;
                case StatusChanged changed when live is not null:
                    live.Status = changed.Status;
                    break;
                case UsageLimitsReported limits:
                    effects = effects with { UsageLimits = limits.Reading };
                    continue;
                case InputRequested requested:
                    var entry = pendingInputs.Open(work, session, PendingInputSourceContract.Managed, requested.Request, requested.Request.ToolUseId ?? requested.Request.RequestId);
                    live?.TrackInput(requested.Request.RequestId, entry.Id);
                    break;
                case InputClosed closed when live?.TakeInput(closed.RequestId) is { } pendingId:
                    agentEvent = pendingInputs.Find(pendingId) is { } closing ? closed with { Resolution = PendingInputResolution.Of(closing.Request, null) } : closed;
                    pendingInputs.Resolve(work, pendingId, Mapper.Map(closed.Status), null);
                    break;
                case UsageReported usage:
                    var priced = pricer.Price(usage);
                    if (usage.Usage.OccurredAt <= session.CostsBookedUntil)
                    {
                        costBefore += priced.Cost.TurnUsd ?? 0;
                    }
                    else if (costs.Create(session, next, priced) is { } record)
                    {
                        work.Store.CostRecords.Add(record);
                        spent += record.CostUsd ?? 0;
                    }

                    agentEvent = priced;
                    break;
            }

            if (mediaBatch is not null && index < preparedMedia.PerEvent.Count)
            {
                mediaBatch.Register(next, preparedMedia.PerEvent[index]);
            }

            var stored = work.Store.AgentEvents.Append(session.Id, next, agentEvent, now);
            SessionStateReducer.Apply(session, agentEvent, next, now);
            if (publishEach)
            {
                work.Events.Publish(new AgentEventAdded(session.Id, session.LaneId, Mapper.Map(stored, agentEvent)));
            }

            effects = effects with
            {
                FileChanged = effects.FileChanged || agentEvent is FileChanged,
                TurnEnded = effects.TurnEnded || agentEvent is StatusChanged { Status: AgentStatus.Idle }
            };
            next++;
        }

        if (effects.TurnEnded)
        {
            SessionStateReducer.EndTurn(session);
            pendingInputs.ResolveAll(work, session.Id, PendingInputSourceContract.Managed, PendingInputStatusContract.Cancelled);
            live?.ClearInputs();
        }

        if (spent > 0)
        {
            effects = effects with { Spend = new BudgetSpend(session.Id, session.LaneId, costBefore, session.TotalCostUsd ?? costBefore + spent, now, spent) };
        }

        mediaBatch?.Complete();
        session.Revision++;
        work.Store.AgentSessions.Update(session);
        work.Events.Publish(new AgentSessionChanged(session.Id, await views.ToContractAsync(session, cancellationToken)));
        return effects;
    }
}
