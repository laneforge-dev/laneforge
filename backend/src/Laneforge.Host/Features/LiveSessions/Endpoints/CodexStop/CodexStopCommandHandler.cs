using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.CodexStop;

internal sealed class CodexStopCommandHandler(LiveSessionMessenger messenger)
    : ICommandHandler<CodexStopCommand, string?>
{
    public async ValueTask<string?> Handle(CodexStopCommand command, CancellationToken cancellationToken) =>
        await messenger.TakeAsync(AgentVendor.Codex, command.SessionId, cancellationToken);
}
