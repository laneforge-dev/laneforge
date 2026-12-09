using Laneforge.Contracts.Features.Share.Endpoints.ShareFile;
using Laneforge.Core.Abstraction.Media;
using Laneforge.Host.Features.Media.Extensions;
using Laneforge.Host.Features.Share.Services;

namespace Laneforge.Host.Features.Share.Endpoints.ShareFile;

internal sealed class ShareFileCommandHandler(
    ShareSessionResolver sessions,
    ISessionMediaRegistry media,
    ILaneforgeDatabase database) : ICommandHandler<ShareFileCommand, ShareFileResponse>
{
    public async ValueTask<ShareFileResponse> Handle(ShareFileCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var session = await sessions.ResolveAsync(request, cancellationToken);
        var capture = await SharedFileReader.ReadAsync(request.Path, request.Caption, [session.Cwd, request.Cwd], cancellationToken);
        var latest = await database.AgentEvents.LatestForSession(session.Id, 0, 1).ToListAsync(cancellationToken);
        var registered = await media.RegisterAsync(
            session.Id,
            latest is [var last] ? last.Sequence : 0,
            [capture],
            cancellationToken);
        var reference = registered[0];
        return new ShareFileResponse(reference.Id, reference.Name, reference.Kind.ToContract());
    }
}
