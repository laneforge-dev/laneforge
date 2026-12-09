using Laneforge.Core.Abstraction.Blobs;

namespace Laneforge.Core.Blobs;

[SingletonService]
internal sealed class BlobSweeper(IBlobStore blobs, BlobReferences references, TimeProvider timeProvider)
{
    public static readonly TimeSpan UnreferencedRetention = TimeSpan.FromHours(1);

    public async Task<int> SweepAsync(CancellationToken cancellationToken)
    {
        var cutoff = timeProvider.GetUtcNow() - UnreferencedRetention;
        var referenced = references.Load();
        var deleted = 0;
        await foreach (var blob in blobs.ListAsync("", cancellationToken))
        {
            if (blob.LastModified < cutoff && !referenced.Contains(blob.Key))
            {
                await blobs.DeleteAsync(blob.Key, cancellationToken);
                deleted++;
            }
        }

        return deleted;
    }
}
