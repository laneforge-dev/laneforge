namespace Laneforge.Git.Repositories;

internal static class GitConflictMarkers
{
    private const int ChunkSize = 64 * 1024;
    private const int Carry = 8;

    public static async Task<bool> AnyAsync(string root, IReadOnlyList<string> paths, IBufferPool pool, CancellationToken cancellationToken)
    {
        using var buffer = pool.Rent<byte>(ChunkSize + Carry);
        var memory = buffer.GetMemory(ChunkSize + Carry);
        foreach (var path in paths)
        {
            try
            {
                if (await FileHasMarkersAsync(Path.Combine(root, path), memory, cancellationToken))
                {
                    return true;
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
            }
        }

        return false;
    }

    private static async Task<bool> FileHasMarkersAsync(string path, Memory<byte> memory, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1, FileOptions.SequentialScan | FileOptions.Asynchronous);
        var carry = 0;
        var atStart = true;
        while (true)
        {
            var read = await stream.ReadAsync(memory.Slice(carry, ChunkSize), cancellationToken);
            if (read == 0)
            {
                return false;
            }

            var total = carry + read;
            if (HasMarker(memory.Span[..total], atStart))
            {
                return true;
            }

            atStart = false;
            carry = KeepTail(memory.Span, total);
        }
    }

    private static bool HasMarker(ReadOnlySpan<byte> span, bool atStart)
    {
        if (atStart && (span.StartsWith("<<<<<<<"u8) || span.StartsWith(">>>>>>>"u8)))
        {
            return true;
        }

        return span.IndexOf("\n<<<<<<<"u8) >= 0 || span.IndexOf("\n>>>>>>>"u8) >= 0;
    }

    private static int KeepTail(Span<byte> span, int total)
    {
        var keep = Math.Min(Carry, total);
        span.Slice(total - keep, keep).CopyTo(span);
        return keep;
    }
}
