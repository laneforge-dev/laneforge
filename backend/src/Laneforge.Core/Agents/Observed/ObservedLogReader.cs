using System.Text;
using System.Security.Cryptography;
using Laneforge.Core.Agents.Observed.Models;

namespace Laneforge.Core.Agents.Observed;

internal static class ObservedLogReader
{
    internal const int MaximumReadBytes = 4 * 1024 * 1024;

    public static async Task<ObservedLogLines> ReadCompleteLinesAsync(
        string path,
        long offset,
        CancellationToken cancellationToken) =>
        await ReadCompleteLinesAsync(path, offset, null, cancellationToken);

    public static async Task<ObservedLogLines> ReadCompleteLinesAsync(
        string path,
        long offset,
        string? expectedBoundaryHash,
        CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            bufferSize: 1,
            FileOptions.Asynchronous);

        var length = stream.Length;
        var boundaryHash = offset <= length
            ? await ReadBoundaryHashAsync(stream, offset, cancellationToken)
            : null;
        var restarted = offset > length
                        || expectedBoundaryHash is not null
                        && !string.Equals(expectedBoundaryHash, boundaryHash, StringComparison.Ordinal);
        var start = restarted ? 0 : offset;
        if (start == length)
        {
            return new ObservedLogLines(
                [],
                start,
                length,
                restarted,
                false,
                await ReadBoundaryHashAsync(stream, start, cancellationToken));
        }

        stream.Seek(start, SeekOrigin.Begin);
        var readLength = (int)Math.Min(length - start, MaximumReadBytes);
        var buffer = new byte[readLength];
        await stream.ReadExactlyAsync(buffer, cancellationToken);

        var lastNewline = Array.LastIndexOf(buffer, (byte)'\n');
        if (lastNewline < 0)
        {
            if (length - start > MaximumReadBytes)
            {
                throw new InvalidDataException($"The agent log contains a line larger than {MaximumReadBytes} bytes.");
            }

            return new ObservedLogLines(
                [],
                start,
                length,
                restarted,
                false,
                await ReadBoundaryHashAsync(stream, start, cancellationToken));
        }

        var text = Encoding.UTF8.GetString(buffer, 0, lastNewline);
        var nextOffset = start + lastNewline + 1;
        return new ObservedLogLines(
            [.. text.Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.Length > 0)],
            nextOffset,
            length,
            restarted,
            start + readLength < length,
            await ReadBoundaryHashAsync(stream, nextOffset, cancellationToken));
    }

    public static async Task<IReadOnlyList<string>> ReadHeadLinesAsync(
        string path,
        int maximumBytes,
        CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            bufferSize: 1,
            FileOptions.Asynchronous);

        var buffer = new byte[(int)Math.Min(stream.Length, maximumBytes)];
        await stream.ReadExactlyAsync(buffer, cancellationToken);
        var lastNewline = Array.LastIndexOf(buffer, (byte)'\n');
        if (lastNewline < 0)
        {
            return [];
        }

        return [.. Encoding.UTF8.GetString(buffer, 0, lastNewline)
            .Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .Where(line => line.Length > 0)];
    }

    public static async Task<IReadOnlyList<string>> ReadTailLinesAsync(
        string path,
        int maximumBytes,
        CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            bufferSize: 1,
            FileOptions.Asynchronous);

        var start = Math.Max(0, stream.Length - maximumBytes);
        var buffer = new byte[(int)(stream.Length - start)];
        stream.Seek(start, SeekOrigin.Begin);
        await stream.ReadExactlyAsync(buffer, cancellationToken);
        var firstLine = start == 0 ? 0 : Array.IndexOf(buffer, (byte)'\n') + 1;
        if (firstLine <= 0 && start > 0)
        {
            return [];
        }

        return [.. Encoding.UTF8.GetString(buffer, firstLine, buffer.Length - firstLine)
            .Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .Where(line => line.Length > 0)];
    }

    private static async Task<string> ReadBoundaryHashAsync(
        FileStream stream,
        long offset,
        CancellationToken cancellationToken)
    {
        const int maximumBoundaryBytes = 4096;
        var buffer = new byte[(int)Math.Min(offset, maximumBoundaryBytes)];
        stream.Seek(offset - buffer.Length, SeekOrigin.Begin);
        await stream.ReadExactlyAsync(buffer, cancellationToken);
        return Convert.ToHexString(SHA256.HashData(buffer));
    }
}
