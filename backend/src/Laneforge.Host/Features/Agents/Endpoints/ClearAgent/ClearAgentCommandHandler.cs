using Laneforge.Host.Features.Agents.Services;

namespace Laneforge.Host.Features.Agents.Endpoints.ClearAgent;

internal sealed class ClearAgentCommandHandler(AgentSessionManager manager)
    : ICommandHandler<ClearAgentCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(ClearAgentCommand command, CancellationToken cancellationToken) =>
        await manager.ClearAsync(command.AgentId, cancellationToken);
}
