using Laneforge.Core.Abstraction.Blobs;
using Laneforge.Core.Media.Models;
using Laneforge.Host.Features.Media.Exceptions;
using Laneforge.Host.Features.Media.Models;
using Laneforge.Host.Features.Media.Services;

namespace Laneforge.Host.Features.Media.Endpoints.GetAgentMediaContent;

internal sealed class GetAgentMediaContentQueryHandler(MediaFiles files, IBlobStore blobs)
    : IQueryHandler<GetAgentMediaContentQuery, MediaContent>
{
    public async ValueTask<MediaContent> Handle(GetAgentMediaContentQuery query, CancellationToken cancellationToken)
    {
        var media = await files.GetAsync(query.AgentId, query.MediaId, cancellationToken);
        if (media is not { Kind: MediaKind.Image, BlobKey: { } blobKey }
            || await blobs.OpenReadAsync(blobKey, cancellationToken) is not { } content)
        {
            throw new MediaNotFoundException(query.MediaId);
        }

        return new MediaContent(content, media.MediaType);
    }
}
