using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.CodexSessionStart;

internal sealed class CodexSessionStartCommandHandler(LiveSessionMessenger messenger)
    : ICommandHandler<CodexSessionStartCommand>
{
    public async ValueTask<Unit> Handle(CodexSessionStartCommand command, CancellationToken cancellationToken)
    {
        await messenger.ConnectAsync(AgentVendor.Codex, command.SessionId, cancellationToken);
        return Unit.Value;
    }
}
