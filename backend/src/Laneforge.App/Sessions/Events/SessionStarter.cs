using System.Globalization;
using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments;
using Laneforge.App.Costs.Budgets;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.PendingInputs;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Events;

[ScopedService]
internal sealed class SessionStarter(
    IAgentFactory agents,
    ISettings<AgentsSettings> agentSettings,
    LiveSessions liveSessions,
    SessionLocks locks,
    AgentRunLoop runLoop,
    AgentEventApplier applier,
    PendingInputCoordinator pendingInputs,
    IUnitOfWorkFactory unitOfWork,
    AttachmentPaths attachmentPaths,
    SessionViews views)
{
    public async Task<LiveSession> LaunchAsync(AgentSessionRecord session, string? resumeExternalId, CancellationToken cancellationToken)
    {
        if (!locks.Lane.TryAcquire(session.LaneId, out var lease))
        {
            throw new LaneBusyException(session.LaneId);
        }

        var agent = agents.Get(session.AgentId);
        var options = new AgentSessionOptions(session.Cwd, session.Mode ?? AgentModes.Default, agentSettings.Current.For(session.AgentId))
        {
            ConciseResponses = session.ConciseResponses,
            CompactCommandOutput = session.CompactCommandOutput,
            AttachmentDirectory = attachmentPaths.SessionFolder(session.Id)
        };

        IAgentSession handle;
        try
        {
            handle = await OpenAsync(agent, resumeExternalId, options, cancellationToken);
        }
        catch (Exception exception)
        {
            lease.Dispose();
            var status = exception is OperationCanceledException ? AgentStatus.Stopped : AgentStatus.Failed;
            await ApplyLifecycleAsync(session.Id, [new ErrorRaised(exception.Message), new StatusChanged(status, null, null)], CancellationToken.None);
            throw;
        }

        var live = liveSessions.Register(new LiveSessionStart(session.Id, session.RepositoryId, session.LaneId, session.AgentId, handle, options.Mode, lease));
        runLoop.Start(live);
        if (handle.ExternalSessionId is { } externalId && externalId != session.ExternalSessionId)
        {
            await ApplyLifecycleAsync(session.Id, [new StatusChanged(AgentStatus.Starting, externalId, null)], cancellationToken);
        }

        return live;
    }

    public Task ReplaceAsync(LiveSession live, CancellationToken cancellationToken) => live.StopAsync(LiveStopReason.Replace, cancellationToken);

    public async Task<AppliedEffects?> EndRunAsync(LiveSession live, CancellationToken cancellationToken)
    {
        using var writeLease = await locks.Write.AcquireAsync(live.SessionId, cancellationToken);
        await using var work = unitOfWork.Begin();
        var session = await work.Store.AgentSessions.FindAnyAsync(live.SessionId, cancellationToken);
        if (session is null)
        {
            return null;
        }

        pendingInputs.ResolveAll(work, session.Id, PendingInputSourceContract.Managed, PendingInputStatusContract.SessionEnded);
        live.ClearInputs();
        session.Revision++;
        work.Store.AgentSessions.Update(session);
        work.Events.Publish(new AgentSessionChanged(session.Id, await views.ToContractAsync(session, cancellationToken)));
        await work.CommitAsync(cancellationToken);
        return AppliedEffects.None(session);
    }

    public async Task StopForBudgetAsync(LiveSession live, BudgetCrossing crossing, CancellationToken cancellationToken)
    {
        var limit = crossing.LimitUsd.ToString("N2", CultureInfo.InvariantCulture);
        var message = crossing.Period is { } period
            ? $"Stopped: the {BudgetExceededException.PeriodName(period)} budget of ${limit} is used up."
            : $"Stopped: this agent reached its budget of ${limit}.";
        await ApplyLifecycleAsync(live.SessionId, [new ErrorRaised(message)], cancellationToken);
        await live.InterruptThenStopAsync(LiveStopReason.Budget, cancellationToken);
    }

    public Task<AgentSessionRecord> ApplyLifecycleAsync(AgentSessionRecord session, IReadOnlyList<AgentEvent> events, CancellationToken cancellationToken) =>
        ApplyLifecycleAsync(session.Id, events, cancellationToken);

    public async Task<AgentSessionRecord> ApplyLifecycleAsync(Guid sessionId, IReadOnlyList<AgentEvent> events, CancellationToken cancellationToken)
    {
        using var writeLease = await locks.Write.AcquireAsync(sessionId, cancellationToken);
        await using var work = unitOfWork.Begin();
        var session = await work.Store.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
        await applier.ApplyAsync(work, session, events, null, publishEach: true, cancellationToken);
        await work.CommitAsync(cancellationToken);
        return session;
    }

    public async Task<AgentSessionRecord> MarkSendFailedAsync(Guid sessionId, string message, AgentSessionStatusContract statusOnFailure, CancellationToken cancellationToken)
    {
        using var writeLease = await locks.Write.AcquireAsync(sessionId, cancellationToken);
        await using var work = unitOfWork.Begin();
        var session = await work.Store.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
        List<AgentEvent> events = [new ErrorRaised(message)];
        if (session.Status == AgentSessionStatusContract.Running)
        {
            events.Add(new StatusChanged(statusOnFailure == AgentSessionStatusContract.Failed ? AgentStatus.Failed : AgentStatus.Idle, null, null));
        }

        await applier.ApplyAsync(work, session, events, null, publishEach: true, cancellationToken);
        await work.CommitAsync(cancellationToken);
        return session;
    }

    private static async Task<IAgentSession> OpenAsync(IAgent agent, string? resumeExternalId, AgentSessionOptions options, CancellationToken cancellationToken)
    {
        if (resumeExternalId is null)
        {
            return await agent.Sessions.StartAsync(options, cancellationToken);
        }

        if (agent.Descriptor.LiveMode == AgentLiveMode.Shared)
        {
            try
            {
                return await agent.LiveSessions.AttachAsync(resumeExternalId, options, cancellationToken);
            }
            catch (AgentLiveUnavailableException)
            {
                return await agent.Sessions.ResumeAsync(resumeExternalId, options, cancellationToken);
            }
        }

        return await agent.Sessions.ResumeAsync(resumeExternalId, options, cancellationToken);
    }
}
