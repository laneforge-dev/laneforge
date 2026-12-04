using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeSessionStart;

internal sealed class ClaudeCodeSessionStartCommandHandler(LiveSessionMessenger messenger)
    : ICommandHandler<ClaudeCodeSessionStartCommand>
{
    public async ValueTask<Unit> Handle(ClaudeCodeSessionStartCommand command, CancellationToken cancellationToken)
    {
        await messenger.ConnectAsync(AgentVendor.ClaudeCode, command.SessionId, cancellationToken);
        return Unit.Value;
    }
}
