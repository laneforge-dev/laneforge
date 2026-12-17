namespace Laneforge.Git.Overlaps;

internal static class UntrackedFileCounter
{
    public const long MaxBytes = 4 * 1024 * 1024;

    private const int ChunkSize = 64 * 1024;

    public static async Task<GitFileDiff> CountAsync(string root, string path, IBufferPool pool, CancellationToken cancellationToken)
    {
        var fullPath = Path.Combine(root, path);
        try
        {
            var info = new FileInfo(fullPath);
            if (!info.Exists || info.Length > MaxBytes)
            {
                return new GitFileDiff(path, 0, 0, [], true);
            }

            using var buffer = pool.Rent<byte>(ChunkSize);
            var memory = buffer.GetMemory(ChunkSize)[..ChunkSize];
            await using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1, FileOptions.SequentialScan | FileOptions.Asynchronous);
            var lines = 0;
            var first = true;
            byte last = (byte)'\n';
            int read;
            while ((read = await stream.ReadAsync(memory, cancellationToken)) > 0)
            {
                var span = memory.Span[..read];
                if (first && span.IndexOf((byte)0) >= 0)
                {
                    return new GitFileDiff(path, 0, 0, [], true);
                }

                first = false;
                lines += span.Count((byte)'\n');
                last = span[^1];
            }

            if (last != (byte)'\n')
            {
                lines++;
            }

            return new GitFileDiff(path, lines, 0, [new GitLineRange(1, Math.Max(lines, 1), false)], false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new GitFileDiff(path, 0, 0, [], true);
        }
    }
}
