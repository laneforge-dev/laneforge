using Laneforge.Host.Features.Agents.Services;

namespace Laneforge.Host.Features.Agents.Endpoints.StopAgent;

internal sealed class StopAgentCommandHandler(AgentSessionManager manager)
    : ICommandHandler<StopAgentCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(StopAgentCommand command, CancellationToken cancellationToken) =>
        await manager.StopAsync(command.AgentId, cancellationToken);
}
