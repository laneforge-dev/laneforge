using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.Agents.Endpoints.SendAgentMessage;

internal sealed class SendAgentMessageCommandHandler(
    AgentSessionManager manager,
    ILaneforgeDatabase database,
    LiveSessionMessenger messenger)
    : ICommandHandler<SendAgentMessageCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(SendAgentMessageCommand command, CancellationToken cancellationToken)
    {
        var session = await database.AgentSessions.GetRequiredAsync(command.AgentId, cancellationToken);
        return session.Kind == AgentSessionKind.Observed
            ? await messenger.EnqueueAsync(session, command.Prompt, cancellationToken)
            : await manager.SendAsync(command.AgentId, command.Prompt, cancellationToken);
    }
}
