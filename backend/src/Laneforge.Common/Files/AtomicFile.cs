namespace Laneforge.Common.Files;

public static class AtomicFile
{
    public static async Task WriteAsync(
        string path,
        ReadOnlyMemory<byte> content,
        AtomicFileOptions options,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        var temporary = $"{fullPath}.{System.Environment.ProcessId}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (var stream = new FileStream(
                             temporary,
                             FileMode.CreateNew,
                             FileAccess.Write,
                             FileShare.None,
                             4096,
                             FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await stream.WriteAsync(content, cancellationToken);
                await stream.FlushAsync(cancellationToken);
                stream.Flush(flushToDisk: true);
            }

            if (!OperatingSystem.IsWindows() && options.UnixMode is { } mode)
            {
                File.SetUnixFileMode(temporary, mode);
            }

            await FileMoves.MoveAsync(temporary, fullPath, overwrite: true, time, cancellationToken);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
