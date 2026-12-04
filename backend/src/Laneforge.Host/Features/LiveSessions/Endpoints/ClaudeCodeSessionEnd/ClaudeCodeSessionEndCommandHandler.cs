using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeSessionEnd;

internal sealed class ClaudeCodeSessionEndCommandHandler(LiveSessionMessenger messenger)
    : ICommandHandler<ClaudeCodeSessionEndCommand>
{
    public async ValueTask<Unit> Handle(ClaudeCodeSessionEndCommand command, CancellationToken cancellationToken)
    {
        await messenger.DisconnectAsync(AgentVendor.ClaudeCode, command.SessionId, cancellationToken);
        return Unit.Value;
    }
}
