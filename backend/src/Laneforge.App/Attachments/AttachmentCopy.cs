using System.Security.Cryptography;
using Laneforge.App.Blobs;
using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.App.Attachments;

[SingletonService]
internal sealed class AttachmentCopy(IBufferPool pool)
{
    public const int BufferBytes = 81920;

    public async Task<AttachmentCopyResult> CopyLimitedAsync(Stream content, string targetPath, string fileName, CancellationToken cancellationToken)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var buffer = pool.Rent<byte>(BufferBytes);
        var memory = buffer.GetMemory(BufferBytes);
        await using var target = new FileStream(targetPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.Asynchronous);
        long total = 0;
        int read;
        while ((read = await content.ReadAsync(memory, cancellationToken)) > 0)
        {
            total += read;
            if (total > AttachmentLimits.MaxFileBytes)
            {
                throw AttachmentRejectedException.TooLarge(fileName);
            }

            hash.AppendData(memory.Span[..read]);
            await target.WriteAsync(memory[..read], cancellationToken);
        }

        return new AttachmentCopyResult(total, BlobKeys.FromHash(hash));
    }

    public async Task CopyAsync(Stream content, string targetPath, CancellationToken cancellationToken)
    {
        using var buffer = pool.Rent<byte>(BufferBytes);
        var memory = buffer.GetMemory(BufferBytes);
        await using var target = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None, 1, FileOptions.Asynchronous);
        int read;
        while ((read = await content.ReadAsync(memory, cancellationToken)) > 0)
        {
            await target.WriteAsync(memory[..read], cancellationToken);
        }
    }
}
