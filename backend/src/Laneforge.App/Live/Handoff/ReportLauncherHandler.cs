using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Launcher;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Live.Channels;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Events;
using Laneforge.App.Sessions.Observed;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Processes;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Live.Handoff;

internal sealed class ReportLauncherHandler(
    IAgentFactory agents,
    ILaneforgeStore store,
    TerminalLeases leases,
    IProcessInfo processes,
    IBudgetGuard budget,
    IAgentAvailability availability,
    ISettings<AgentsSettings> agentSettings,
    IRuntimeLocks locks,
    LiveSessions liveSessions,
    SessionStarter starter,
    ObservedIngestion ingestion,
    TimeProvider time) : ICommandHandler<ReportLauncherCommand, AgentLaunchDecision>
{
    public async ValueTask<AgentLaunchDecision> Handle(ReportLauncherCommand command, CancellationToken cancellationToken)
    {
        var report = command.Report;
        IAgent agent;
        try
        {
            agent = agents.Get(report.Agent);
        }
        catch (AgentNotFoundException)
        {
            return AgentLaunchDecision.Blocked;
        }

        if (agent.Descriptor.LiveMode != AgentLiveMode.Exclusive
            || report.ExternalSessionId is not { Length: > 0 } externalId
            || report.LaunchId == Guid.Empty
            || report.ProcessId < 2)
        {
            return AgentLaunchDecision.Blocked;
        }

        var key = new LiveChannelKey(report.Agent, externalId);
        var now = time.GetUtcNow();
        if (report.Phase == AgentLaunchPhase.Running)
        {
            leases.Claim(key, report.LaunchId, report.ProcessId, now);
        }

        using var gate = await locks.AcquireAsync(new TerminalHandoffLock(key), cancellationToken);
        if (leases.Find(key) is not { } lease)
        {
            return AgentLaunchDecision.Blocked;
        }

        if (report.Phase == AgentLaunchPhase.Running
            && (lease.Ownership == TerminalOwnership.Returned
                || (lease.Ownership == TerminalOwnership.Terminal && now - lease.LastSeen > TerminalLeases.HeartbeatLifetime && processes.HasExited(lease.Pid))))
        {
            lease.LaunchId = report.LaunchId;
            lease.Pid = report.ProcessId;
            lease.TakeoverUntil = null;
            lease.Ownership = TerminalOwnership.Terminal;
        }

        if (report.LaunchId != lease.LaunchId || report.ProcessId != lease.Pid)
        {
            return AgentLaunchDecision.Blocked;
        }

        var decision = report.Phase switch
        {
            AgentLaunchPhase.Running when lease.Ownership == TerminalOwnership.Terminal => Heartbeat(lease, now),
            AgentLaunchPhase.Exited => await CompleteAsync(agent, externalId, report.ProcessId, lease, now, cancellationToken),
            AgentLaunchPhase.Return => await ReturnAsync(agent, externalId, lease, now, cancellationToken),
            _ => AgentLaunchDecision.Blocked
        };
        leases.Touch(key, lease);
        return decision;
    }

    private static AgentLaunchDecision Heartbeat(TerminalLease lease, DateTimeOffset now)
    {
        lease.LastSeen = now;
        return lease.TakeoverUntil > now ? AgentLaunchDecision.Stop : AgentLaunchDecision.Run;
    }

    private async Task<AgentLaunchDecision> CompleteAsync(IAgent agent, string externalId, int pid, TerminalLease lease, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (lease.Ownership == TerminalOwnership.App)
        {
            return AgentLaunchDecision.Moved;
        }

        if (lease.Ownership != TerminalOwnership.Terminal
            || lease.TakeoverUntil is not { } until
            || until <= now
            || !processes.HasExited(pid)
            || await agent.LiveSessions.IsHeldAsync(externalId, agentSettings.Current.For(agent.Descriptor.Id), cancellationToken)
            || await store.AgentSessions.FindByExternalIdAsync(agent.Descriptor.Id, externalId, cancellationToken)
                is not { Kind: AgentSessionKindContract.Observed, DeletedAt: null } session)
        {
            return AgentLaunchDecision.Blocked;
        }

        try
        {
            budget.EnsureNewWorkAllowed(session.TotalCostUsd);
            await availability.EnsureReadyAsync(session.AgentId, cancellationToken);
        }
        catch (LaneforgeException)
        {
            return AgentLaunchDecision.Blocked;
        }

        using (await locks.AcquireAsync(new SessionLifecycleLock(session.Id), cancellationToken))
        {
            await ingestion.CatchUpAsync(session, CancellationToken.None);
            await ingestion.TakeOverAsync(session.Id, CancellationToken.None);
        }

        lease.Ownership = TerminalOwnership.App;
        return AgentLaunchDecision.Moved;
    }

    private async Task<AgentLaunchDecision> ReturnAsync(IAgent agent, string externalId, TerminalLease lease, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (lease.Ownership == TerminalOwnership.Returned)
        {
            return AgentLaunchDecision.Returned;
        }

        if (lease.Ownership != TerminalOwnership.App
            || await store.AgentSessions.FindByExternalIdAsync(agent.Descriptor.Id, externalId, cancellationToken)
                is not { Kind: AgentSessionKindContract.Managed, DeletedAt: null } session)
        {
            return AgentLaunchDecision.Blocked;
        }

        using (await locks.AcquireAsync(new SessionLifecycleLock(session.Id), cancellationToken))
        {
            var current = await store.AgentSessions.GetRequiredAsync(session.Id, cancellationToken);
            if (liveSessions.Find(session.Id) is { } live)
            {
                if (current.Status is AgentSessionStatusContract.Starting or AgentSessionStatusContract.Running)
                {
                    return AgentLaunchDecision.Busy;
                }

                await starter.ReplaceAsync(live, cancellationToken);
            }

            await ingestion.ReturnToTerminalAsync(session.Id, CancellationToken.None);
        }

        lease.LastSeen = now;
        lease.Ownership = TerminalOwnership.Returned;
        return AgentLaunchDecision.Returned;
    }
}
