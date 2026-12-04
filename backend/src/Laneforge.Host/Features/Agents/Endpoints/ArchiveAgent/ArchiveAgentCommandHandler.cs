using Laneforge.Host.Features.Agents.Services;

namespace Laneforge.Host.Features.Agents.Endpoints.ArchiveAgent;

internal sealed class ArchiveAgentCommandHandler(AgentSessionManager manager)
    : ICommandHandler<ArchiveAgentCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(ArchiveAgentCommand command, CancellationToken cancellationToken) =>
        await manager.ArchiveAsync(command.AgentId, cancellationToken);
}
