using Laneforge.Host.Features.Agents.Services;

namespace Laneforge.Host.Features.Agents.Endpoints.UnarchiveAgent;

internal sealed class UnarchiveAgentCommandHandler(AgentSessionManager manager)
    : ICommandHandler<UnarchiveAgentCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(UnarchiveAgentCommand command, CancellationToken cancellationToken) =>
        await manager.UnarchiveAsync(command.AgentId, cancellationToken);
}
