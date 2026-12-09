using Laneforge.Core.Abstraction.Media;
using Laneforge.Host.Features.Media.Services;

namespace Laneforge.Host.Features.Media.Endpoints.RevealAgentMedia;

internal sealed class RevealAgentMediaCommandHandler(MediaFiles files, IFileLauncher launcher)
    : ICommandHandler<RevealAgentMediaCommand>
{
    public async ValueTask<Unit> Handle(RevealAgentMediaCommand command, CancellationToken cancellationToken)
    {
        var path = await files.GetExistingPathAsync(command.AgentId, command.MediaId, cancellationToken);
        await launcher.RevealAsync(path, cancellationToken);
        return Unit.Value;
    }
}
