using Laneforge.App.Abstraction.Media;
using Mediator;

namespace Laneforge.App.Media.Reveal;

internal sealed class RevealAgentMediaHandler(MediaFiles files, IFileLauncher launcher) : ICommandHandler<RevealAgentMediaCommand>
{
    public async ValueTask<Unit> Handle(RevealAgentMediaCommand command, CancellationToken cancellationToken)
    {
        await launcher.RevealAsync(await files.ExistingPathAsync(command.SessionId, command.MediaId, cancellationToken), cancellationToken);
        return Unit.Value;
    }
}
