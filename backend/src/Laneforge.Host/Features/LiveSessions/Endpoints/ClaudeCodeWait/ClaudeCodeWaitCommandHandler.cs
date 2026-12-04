using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeWait;

internal sealed class ClaudeCodeWaitCommandHandler(LiveSessionMessenger messenger)
    : ICommandHandler<ClaudeCodeWaitCommand, string?>
{
    public async ValueTask<string?> Handle(ClaudeCodeWaitCommand command, CancellationToken cancellationToken)
    {
        return await messenger.WaitAsync(AgentVendor.ClaudeCode, command.SessionId, cancellationToken);
    }
}
