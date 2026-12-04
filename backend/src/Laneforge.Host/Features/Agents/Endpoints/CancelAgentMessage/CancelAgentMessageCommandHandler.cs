using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.Agents.Endpoints.CancelAgentMessage;

internal sealed class CancelAgentMessageCommandHandler(LiveSessionMessenger messenger)
    : ICommandHandler<CancelAgentMessageCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(CancelAgentMessageCommand command, CancellationToken cancellationToken) =>
        await messenger.CancelAsync(command.AgentId, command.MessageId, cancellationToken);
}
