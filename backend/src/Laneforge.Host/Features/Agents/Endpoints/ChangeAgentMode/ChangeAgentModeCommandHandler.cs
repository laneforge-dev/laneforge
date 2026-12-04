using Laneforge.Host.Features.Agents.Services;

namespace Laneforge.Host.Features.Agents.Endpoints.ChangeAgentMode;

internal sealed class ChangeAgentModeCommandHandler(AgentSessionManager manager)
    : ICommandHandler<ChangeAgentModeCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(ChangeAgentModeCommand command, CancellationToken cancellationToken) =>
        await manager.ChangeModeAsync(command.AgentId, command.Mode, cancellationToken);
}
