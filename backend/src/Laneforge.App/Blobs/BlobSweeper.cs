using Laneforge.App.Abstraction.Blobs;
using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.App.Blobs;

[ScopedService]
internal sealed class BlobSweeper(IBlobStore blobs, BlobReferences references, ILaneforgeDirectories directories, TimeProvider timeProvider)
{
    public static readonly TimeSpan UnreferencedRetention = TimeSpan.FromHours(1);

    public async Task<int> SweepAsync(CancellationToken cancellationToken)
    {
        var cutoff = timeProvider.GetUtcNow() - UnreferencedRetention;
        var referenced = await references.LoadAsync(cancellationToken);
        var deleted = 0;
        await foreach (var blob in blobs.ListAsync("", cancellationToken))
        {
            if (blob.LastModified < cutoff && !referenced.Contains(blob.Key))
            {
                await blobs.DeleteAsync(blob.Key, cancellationToken);
                deleted++;
            }
        }

        RemoveStaleTemporaryFiles(cutoff);
        return deleted;
    }

    private void RemoveStaleTemporaryFiles(DateTimeOffset cutoff)
    {
        var temporary = Path.Combine(directories.Blobs, FileSystemBlobStore.TemporaryFolder);
        if (!Directory.Exists(temporary))
        {
            return;
        }

        var utcCutoff = cutoff.UtcDateTime;
        foreach (var file in new DirectoryInfo(temporary).EnumerateFiles())
        {
            if (file.LastWriteTimeUtc < utcCutoff)
            {
                BlobFiles.TryDelete(file.FullName);
            }
        }
    }
}
