using Laneforge.App.Abstraction.Blobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.Contracts.Media.Models;
using Mediator;

namespace Laneforge.App.Media.Content;

internal sealed class GetAgentMediaContentHandler(ILaneforgeStore store, SessionMediaRegistry registry, IBlobStore blobs)
    : IQueryHandler<GetAgentMediaContentQuery, MediaContent>
{
    public async ValueTask<MediaContent> Handle(GetAgentMediaContentQuery query, CancellationToken cancellationToken)
    {
        var media = await registry.FindAsync(store, query.SessionId, query.MediaId, cancellationToken)
                    ?? throw new MediaNotFoundException(query.MediaId);
        if (media is { Kind: AgentMediaKindContract.Image, BlobId: { } blobId })
        {
            var content = await blobs.OpenReadAsync(blobId, cancellationToken) ?? throw new MediaNotFoundException(query.MediaId);
            return new MediaContent(content, media.MediaType, media.Name);
        }

        if (media.Path is not { } path || !File.Exists(path))
        {
            throw new MediaFileMissingException(query.MediaId);
        }

        return new MediaContent(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.Asynchronous), media.MediaType, media.Name);
    }
}
