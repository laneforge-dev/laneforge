using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Abstraction.Startup;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Startup;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Recovery;

internal sealed class SessionRecovery(IUnitOfWorkFactory unitOfWork, TimeProvider time) : IStartupRecovery
{
    public StartupRecoveryStage Stage => StartupRecoveryStage.Sessions;

    public async Task RecoverAsync(CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        var stale = await work.Store.AgentSessions.Active()
            .Where(session => session.Kind == AgentSessionKindContract.Managed
                              && (session.Status == AgentSessionStatusContract.Starting
                                  || session.Status == AgentSessionStatusContract.Running
                                  || session.Status == AgentSessionStatusContract.Idle))
            .ToListAsync(cancellationToken);
        if (stale.Count == 0)
        {
            return;
        }

        var now = time.GetUtcNow();
        foreach (var session in stale)
        {
            session.Status = session is { Status: AgentSessionStatusContract.Idle, ExternalSessionId: not null }
                ? AgentSessionStatusContract.Resumable
                : AgentSessionStatusContract.Stopped;
            session.UpdatedAt = now;
            session.Revision++;
            work.Store.AgentSessions.Update(session);
        }

        await work.CommitAsync(cancellationToken);
    }
}
