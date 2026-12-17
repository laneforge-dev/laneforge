using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Contracts.Events;

namespace Laneforge.App.Sessions.Archive;

[ScopedService]
internal sealed class SessionArchiving(IUnitOfWorkFactory unitOfWork, SessionViews views)
{
    public async Task<AgentSessionRecord> SetArchivedAtAsync(Guid sessionId, DateTimeOffset? archivedAt, CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        var session = await work.Store.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
        session.ArchivedAt = archivedAt;
        session.Revision++;
        work.Store.AgentSessions.Update(session);
        work.Events.Publish(new AgentSessionChanged(session.Id, await views.ToContractAsync(session, cancellationToken)));
        await work.CommitAsync(cancellationToken);
        return session;
    }
}
