using Laneforge.App.Abstraction.Media;
using Mediator;

namespace Laneforge.App.Media.Open;

internal sealed class OpenAgentMediaHandler(MediaFiles files, IFileLauncher launcher) : ICommandHandler<OpenAgentMediaCommand>
{
    public async ValueTask<Unit> Handle(OpenAgentMediaCommand command, CancellationToken cancellationToken)
    {
        await launcher.OpenAsync(await files.ExistingPathAsync(command.SessionId, command.MediaId, cancellationToken), cancellationToken);
        return Unit.Value;
    }
}
