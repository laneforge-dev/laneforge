using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.Agents.Endpoints.MarkAgentRead;

internal sealed class MarkAgentReadCommandHandler(
    AgentResponseTracker responses,
    AgentSessionManager manager,
    LiveSessionRegistry liveSessions)
    : ICommandHandler<MarkAgentReadCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(MarkAgentReadCommand command, CancellationToken cancellationToken)
    {
        var session = await responses.MarkReadAsync(command.AgentId, cancellationToken)
                      ?? throw new AgentNotFoundException(command.AgentId);
        return session.ToContract(manager.IsLive(session.Id), liveSessions);
    }
}
