using Laneforge.Host.Features.Agents.Services;

namespace Laneforge.Host.Features.Agents.Endpoints.InterruptAgent;

internal sealed class InterruptAgentCommandHandler(AgentSessionManager manager)
    : ICommandHandler<InterruptAgentCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(InterruptAgentCommand command, CancellationToken cancellationToken) =>
        await manager.InterruptAsync(command.AgentId, cancellationToken);
}
