using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeStop;

internal sealed class ClaudeCodeStopCommandHandler(LiveSessionMessenger messenger)
    : ICommandHandler<ClaudeCodeStopCommand, string?>
{
    public async ValueTask<string?> Handle(ClaudeCodeStopCommand command, CancellationToken cancellationToken)
    {
        return await messenger.TakeAsync(AgentVendor.ClaudeCode, command.SessionId, cancellationToken);
    }
}
