using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.Agents.Endpoints.GetAgents;

internal sealed class GetAgentsQueryHandler(ILaneforgeDatabase database, AgentSessionManager manager,
    LiveSessionRegistry liveSessions)
    : IQueryHandler<GetAgentsQuery, IReadOnlyList<AgentSessionContract>>
{
    public async ValueTask<IReadOnlyList<AgentSessionContract>> Handle(GetAgentsQuery query, CancellationToken cancellationToken) =>
    [
        .. (await database.AgentSessions.NewestFirst().ToListAsync(cancellationToken)).Select(session => session.ToContract(manager.IsLive(session.Id), liveSessions))
    ];
}
