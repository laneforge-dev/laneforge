using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;

namespace Laneforge.App.Blobs;

[ScopedService]
internal sealed class BlobReferences(ILaneforgeStore store)
{
    public async Task<IReadOnlySet<string>> LoadAsync(CancellationToken cancellationToken)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in await store.Attachments.Select(attachment => attachment.BlobKey).ToListAsync(cancellationToken))
        {
            keys.Add(key);
        }

        foreach (var key in await store.SessionMedia.Where(media => media.BlobId != null).Select(media => media.BlobId!).ToListAsync(cancellationToken))
        {
            keys.Add(key);
        }

        return keys;
    }
}
