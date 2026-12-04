using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.CodexSessionEnd;

internal sealed class CodexSessionEndCommandHandler(LiveSessionMessenger messenger)
    : ICommandHandler<CodexSessionEndCommand>
{
    public async ValueTask<Unit> Handle(CodexSessionEndCommand command, CancellationToken cancellationToken)
    {
        await messenger.DisconnectAsync(AgentVendor.Codex, command.SessionId, cancellationToken);
        return Unit.Value;
    }
}
