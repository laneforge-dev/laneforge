using Laneforge.Host.Features.Agents.Services;

namespace Laneforge.Host.Features.Agents.Endpoints.GetAgent;

internal sealed class GetAgentQueryHandler(AgentSessionManager manager) : IQueryHandler<GetAgentQuery, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(GetAgentQuery query, CancellationToken cancellationToken) =>
        await manager.GetContractAsync(query.AgentId, cancellationToken);
}
