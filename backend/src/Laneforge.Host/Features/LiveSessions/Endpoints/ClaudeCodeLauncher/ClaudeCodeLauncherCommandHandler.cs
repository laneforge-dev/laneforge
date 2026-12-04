using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeLauncher;

internal sealed class ClaudeCodeLauncherCommandHandler(ClaudeTerminalHandoff handoff)
    : ICommandHandler<ClaudeCodeLauncherCommand, string>
{
    public async ValueTask<string> Handle(ClaudeCodeLauncherCommand command, CancellationToken cancellationToken) =>
        await handoff.UpdateAsync(command.Input, cancellationToken);
}
