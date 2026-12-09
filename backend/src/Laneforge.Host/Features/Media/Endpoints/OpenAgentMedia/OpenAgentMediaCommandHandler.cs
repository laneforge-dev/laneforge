using Laneforge.Core.Abstraction.Media;
using Laneforge.Host.Features.Media.Services;

namespace Laneforge.Host.Features.Media.Endpoints.OpenAgentMedia;

internal sealed class OpenAgentMediaCommandHandler(MediaFiles files, IFileLauncher launcher)
    : ICommandHandler<OpenAgentMediaCommand>
{
    public async ValueTask<Unit> Handle(OpenAgentMediaCommand command, CancellationToken cancellationToken)
    {
        var path = await files.GetExistingPathAsync(command.AgentId, command.MediaId, cancellationToken);
        await launcher.OpenAsync(path, cancellationToken);
        return Unit.Value;
    }
}
