using Laneforge.Core.Store.Exceptions;
using System.Globalization;
using Laneforge.Host.Features.Agents.Events;
using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Extensions;

namespace Laneforge.Host.Features.Agents.Services;

internal sealed partial class AgentSessionManager
{
    private async Task ApplyEventAsync(Guid sessionId, AgentEvent rawEvent)
    {
        var pricedEvent = pricer.Price(rawEvent);
        var media = await mediaRegistrar.PrepareAsync([pricedEvent], CancellationToken.None);
        var now = timeProvider.GetUtcNow();
        AgentSession? before = null;
        var after = await writer.UpdateAsync(
            sessionId,
            async session =>
            {
                before = session;
                var agentEvent = (await mediaRegistrar.AttachAsync(sessionId, [pricedEvent], media, CancellationToken.None))[0];
                events.AddEvent(new AgentEventRecorded(database.AgentEvents.Add(sessionId, agentEvent, now)));
                var updated = session with
                {
                    Status = agentEvent.Kind == AgentEventKind.Prompt ? AgentSessionStatus.Running : agentEvent.Status ?? session.Status,
                    ExternalSessionId = agentEvent.Kind == AgentEventKind.Cleared
                        ? null
                        : agentEvent.ExternalSessionId ?? session.ExternalSessionId,
                    Mode = agentEvent.Kind == AgentEventKind.ModeChanged ? agentEvent.Text : session.Mode,
                    TotalCostUsd = agentEvent.CostUsd is { } cost ? (session.TotalCostUsd ?? 0) + cost : session.TotalCostUsd,
                    CostEstimated = session.CostEstimated || agentEvent.CostSource == CostSource.Estimated,
                    UpdatedAt = now
                };
                if (agentEvent.Kind == AgentEventKind.Cleared)
                {
                    updated = updated.MarkResponseRead();
                }

                return verificationTracker.Observe(sessionId, agentEvent) is { } verification
                    ? updated with
                    {
                        LastVerificationCommand = verification.Command,
                        LastVerificationPassed = verification.Passed,
                        LastVerificationAt = now
                    }
                    : updated;
            },
            CancellationToken.None);

        if (before is { Kind: AgentSessionKind.Managed } session
            && after is not null
            && budgets.Current.PerAgentUsd is > 0 and var limit
            && (session.TotalCostUsd ?? 0) < limit
            && after.TotalCostUsd >= limit)
        {
            _ = scopes.Start(() => scopes.RunAsync(manager => manager.StopForBudgetAsync(sessionId, limit)));
        }
    }

    public async Task StopForBudgetAsync(Guid sessionId, double budget)
    {
        try
        {
            await ApplyEventAsync(
                sessionId,
                new AgentEvent(
                    AgentEventKind.Error,
                    Text: string.Create(CultureInfo.InvariantCulture, $"Stopped: this agent reached its budget of ${budget:N2}."),
                    IsError: true));
            await StopAsync(sessionId, CancellationToken.None);
        }
        catch (Exception exception) when (exception is StoreException or InvalidOperationException or AgentNotFoundException)
        {
            LogEventFailed(sessionId, exception);
        }
    }
}
