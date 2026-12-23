using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Get;

internal sealed class GetSessionHandler(ILaneforgeStore store, SessionViews views) : IQueryHandler<GetSessionQuery, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(GetSessionQuery query, CancellationToken cancellationToken) =>
        await views.ToContractAsync(await store.AgentSessions.GetRequiredAsync(query.SessionId, cancellationToken), cancellationToken);
}
