using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodePendingInput;

internal sealed class ClaudeCodePendingInputCommandHandler(ClaudePendingInputHooks hooks)
    : ICommandHandler<ClaudeCodePendingInputCommand, string?>
{
    public async ValueTask<string?> Handle(ClaudeCodePendingInputCommand command, CancellationToken cancellationToken) =>
        await hooks.HandleAsync(command.Input, cancellationToken);
}
