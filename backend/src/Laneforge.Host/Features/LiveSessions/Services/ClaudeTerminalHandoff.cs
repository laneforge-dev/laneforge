using Laneforge.Contracts.Features.LiveSessions.Models;
using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.LiveSessions.Models;
using Laneforge.Host.Features.Settings.Services;

namespace Laneforge.Host.Features.LiveSessions.Services;

[ScopedService]
internal sealed class ClaudeTerminalHandoff(
    ClaudeTerminalLeases leases,
    ILaneforgeDatabase database,
    ObservedSessionIngestor ingestor,
    AgentSessionManager manager,
    SettingsService settings,
    IClaudeTerminalProcesses processes,
    TimeProvider timeProvider)
{
    private static readonly TimeSpan HeartbeatLifetime = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan TakeoverLifetime = TimeSpan.FromMinutes(5);

    public async Task<bool> RequestAsync(AgentSession session, CancellationToken cancellationToken)
    {
        if (session is not { Vendor: AgentVendor.ClaudeCode, Kind: AgentSessionKind.Observed, ExternalSessionId: { } id }
            || !leases.Launches.TryGetValue(id, out var lease))
        {
            return false;
        }

        await lease.Gate.WaitAsync(cancellationToken);
        try
        {
            var now = timeProvider.GetUtcNow();
            if (lease.State == ClaudeTerminalOwnership.Returned && now - lease.LastSeen <= HeartbeatLifetime)
            {
                throw new AgentSessionActiveException(session.Id);
            }

            if (lease.State != ClaudeTerminalOwnership.Terminal || now - lease.LastSeen > HeartbeatLifetime)
            {
                return false;
            }

            lease.TakeoverUntil = now + TakeoverLifetime;
            return true;
        }
        finally
        {
            lease.Gate.Release();
        }
    }

    public async Task<string> UpdateAsync(ClaudeLauncherContract input, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(input.SessionId, out _) || input.LaunchId == Guid.Empty || input.Pid < 2)
        {
            return "blocked";
        }

        var now = timeProvider.GetUtcNow();
        if (input.Phase == "running")
        {
            foreach (var entry in leases.Launches.Where(entry =>
                         entry.Value.State != ClaudeTerminalOwnership.App && now - entry.Value.LastSeen > TakeoverLifetime))
            {
                if (entry.Value.Gate.Wait(0))
                {
                    try
                    {
                        if (entry.Value.State != ClaudeTerminalOwnership.App && now - entry.Value.LastSeen > TakeoverLifetime)
                        {
                            leases.Launches.TryRemove(entry);
                        }
                    }
                    finally
                    {
                        entry.Value.Gate.Release();
                    }
                }
            }

            leases.Launches.GetOrAdd(input.SessionId, _ => new ClaudeTerminalLease(input.LaunchId, input.Pid, now));
        }

        if (!leases.Launches.TryGetValue(input.SessionId, out var lease))
        {
            return "blocked";
        }

        await lease.Gate.WaitAsync(cancellationToken);
        try
        {
            if (input.Phase == "running" && (lease.State == ClaudeTerminalOwnership.Returned
                || (lease.State == ClaudeTerminalOwnership.Terminal && now - lease.LastSeen > HeartbeatLifetime
                    && ClaudeTerminalProcesses.HasExited(lease.Pid))))
            {
                lease.LaunchId = input.LaunchId;
                lease.Pid = input.Pid;
                lease.TakeoverUntil = null;
                lease.State = ClaudeTerminalOwnership.Terminal;
            }

            if (input.LaunchId != lease.LaunchId || input.Pid != lease.Pid)
            {
                return "blocked";
            }

            if (input.Phase == "running" && lease.State == ClaudeTerminalOwnership.Terminal)
            {
                lease.LastSeen = now;
                return lease.TakeoverUntil > now ? "stop" : "run";
            }

            if (input.Phase == "exited")
            {
                return await CompleteAsync(input, lease, now, cancellationToken);
            }

            if (input.Phase == "return")
            {
                return await ReturnAsync(input, lease, cancellationToken);
            }

            return "blocked";
        }
        finally
        {
            lease.Gate.Release();
        }
    }

    private async Task<string> CompleteAsync(
        ClaudeLauncherContract input,
        ClaudeTerminalLease lease,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (lease.State == ClaudeTerminalOwnership.App)
        {
            return "moved";
        }

        if (lease.State != ClaudeTerminalOwnership.Terminal || lease.TakeoverUntil is not { } until || until <= now
            || !ClaudeTerminalProcesses.HasExited(input.Pid)
            || await processes.IsActiveAsync(input.SessionId, cancellationToken) is not false
            || await database.AgentSessions.FindByExternalIdAsync(AgentVendor.ClaudeCode, input.SessionId, cancellationToken)
                is not { Kind: AgentSessionKind.Observed } session)
        {
            return "blocked";
        }

        var mode = (await settings.GetAsync(cancellationToken)).DefaultMode;
        await ingestor.TakeOverAsync(session.Id, true, mode, CancellationToken.None);
        lease.State = ClaudeTerminalOwnership.App;
        return "moved";
    }

    private async Task<string> ReturnAsync(ClaudeLauncherContract input, ClaudeTerminalLease lease, CancellationToken cancellationToken)
    {
        if (lease.State == ClaudeTerminalOwnership.Returned)
        {
            return "returned";
        }

        if (lease.State != ClaudeTerminalOwnership.App
            || await database.AgentSessions.FindByExternalIdAsync(AgentVendor.ClaudeCode, input.SessionId, cancellationToken)
                is not { Kind: AgentSessionKind.Managed } session)
        {
            return "blocked";
        }

        if (!await manager.ReturnToTerminalAsync(session.Id, input.SessionId, cancellationToken))
        {
            return "busy";
        }

        lease.LastSeen = timeProvider.GetUtcNow();
        lease.State = ClaudeTerminalOwnership.Returned;
        return "returned";
    }
}
