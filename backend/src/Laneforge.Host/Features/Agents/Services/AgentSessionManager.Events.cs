using Laneforge.Core.Store.Exceptions;
using System.Globalization;
using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Extensions;

namespace Laneforge.Host.Features.Agents.Services;

internal sealed partial class AgentSessionManager
{
    private async Task ApplyEventAsync(Guid sessionId, AgentEvent rawEvent)
    {
        var agentEvent = pricer.Price(rawEvent);
        double? reachedBudget = null;
        await revisions.Locks.RunAsync(sessionId, async () =>
        {
            var now = timeProvider.GetUtcNow();
            var record = database.AgentEvents.Add(sessionId, agentEvent, now);
            if (await database.AgentSessions.FindAsync(sessionId, CancellationToken.None) is not { } session)
            {
                await database.SaveChangesAsync(CancellationToken.None);
                publisher.PublishEvent(record);
                return;
            }

            var updated = session with
            {
                Status = agentEvent.Kind == AgentEventKind.Prompt ? AgentSessionStatus.Running : agentEvent.Status ?? session.Status,
                ExternalSessionId = agentEvent.Kind == AgentEventKind.Cleared
                    ? null
                    : agentEvent.ExternalSessionId ?? session.ExternalSessionId,
                Mode = agentEvent.Kind == AgentEventKind.ModeChanged ? agentEvent.Text : session.Mode,
                TotalCostUsd = agentEvent.CostUsd is { } cost ? (session.TotalCostUsd ?? 0) + cost : session.TotalCostUsd,
                CostEstimated = session.CostEstimated || agentEvent.CostSource == CostSource.Estimated,
                UpdatedAt = now,
                Revision = session.Revision + 1
            };

            database.AgentSessions.Update(updated);
            var verification = verificationTracker.Observe(sessionId, agentEvent);
            if (verification is not null)
            {
                database.AgentSessions.SetLastVerification(sessionId, verification.Command, verification.Passed, now);
                updated = updated with
                {
                    LastVerificationCommand = verification.Command,
                    LastVerificationPassed = verification.Passed,
                    LastVerificationAt = now
                };
            }

            await database.SaveChangesAsync(CancellationToken.None);
            publisher.PublishEvent(record);
            if (verification is not null
                || updated.Status != session.Status
                || updated.ExternalSessionId != session.ExternalSessionId
                || updated.Mode != session.Mode
                || !Nullable.Equals(updated.TotalCostUsd, session.TotalCostUsd))
            {
                PublishSession(updated);
            }

            if (session.Kind == AgentSessionKind.Managed
                && budgets.Current.PerAgentUsd is > 0 and var limit
                && (session.TotalCostUsd ?? 0) < limit
                && updated.TotalCostUsd >= limit)
            {
                reachedBudget = limit;
            }
        });

        if (reachedBudget is { } budget)
        {
            _ = Task.Run(() => StopForBudgetAsync(sessionId, budget), CancellationToken.None);
        }
    }

    private async Task StopForBudgetAsync(Guid sessionId, double budget)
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
