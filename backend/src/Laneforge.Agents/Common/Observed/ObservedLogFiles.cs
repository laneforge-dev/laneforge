using System.IO.Enumeration;
using Laneforge.Agents.Abstraction.Observed;

namespace Laneforge.Agents.Common.Observed;

[SingletonService]
internal sealed class ObservedLogFiles(IBufferPool pool, IOptions<ObservedOptions> options)
{
    public IReadOnlyList<ObservedSource> FindChanged(ObservedSearch search, DateTimeOffset since)
    {
        if (!Directory.Exists(search.Root))
        {
            return [];
        }

        var sinceUtc = since.UtcDateTime;
        var enumeration = new FileSystemEnumerable<ObservedSource>(
            search.Root,
            static (ref FileSystemEntry entry) => new ObservedSource(entry.ToFullPath(), entry.Length, new DateTimeOffset(entry.LastWriteTimeUtc.UtcDateTime, TimeSpan.Zero)),
            new EnumerationOptions { RecurseSubdirectories = search.MaxDepth > 0, MaxRecursionDepth = Math.Max(search.MaxDepth, 0), IgnoreInaccessible = true })
        {
            ShouldIncludePredicate = (ref FileSystemEntry entry) =>
                !entry.IsDirectory
                && entry.LastWriteTimeUtc.UtcDateTime > sinceUtc
                && FileSystemName.MatchesSimpleExpression(search.FilePattern, entry.FileName),
            ShouldRecursePredicate = (ref FileSystemEntry entry) =>
                search.ShouldRecurse is null || search.ShouldRecurse(entry.ToFullPath(), since)
        };

        var found = new List<ObservedSource>();
        foreach (var source in enumeration)
        {
            found.Add(source);
        }

        found.Sort(static (left, right) => string.CompareOrdinal(left.Key, right.Key));
        return found;
    }

    public static ObservedSource? Describe(string path)
    {
        var file = new FileInfo(path);
        return file.Exists ? new ObservedSource(file.FullName, file.Length, new DateTimeOffset(file.LastWriteTimeUtc, TimeSpan.Zero)) : null;
    }

    public async Task<ObservedRead> ReadAsync<TParser, TState>(
        string path, ObservedPosition position, TParser parser, TState state, List<AgentEvent> events, CancellationToken cancellationToken)
        where TParser : struct, IObservedLineParser<TState>
        where TState : IObservedState
    {
        var limits = options.Value;
        await using var stream = OpenRead(path);
        var length = stream.Length;
        var restarted = position.Offset > length
                        || position.Offset > 0 && !string.Equals(await ObservedBoundary.HashAsync(stream, position.Offset, pool, cancellationToken), position.BoundaryHash, StringComparison.Ordinal);
        if (restarted)
        {
            state.Reset();
            position = ObservedPosition.Start;
        }

        var offset = position.Offset;
        var end = Math.Min(length, offset + limits.MaxReadBytes);
        var buffer = pool.Rent<byte>(limits.ChunkBytes);
        try
        {
            stream.Seek(offset, SeekOrigin.Begin);
            while (offset + buffer.Length < end)
            {
                var want = (int)Math.Min(limits.ChunkBytes, end - offset - buffer.Length);
                var read = await stream.ReadAsync(buffer.GetMemory(want)[..want], cancellationToken);
                if (read == 0)
                {
                    break;
                }

                buffer.Advance(read);
                var consumed = ObservedLines.Parse(buffer.WrittenSpan, parser, state, events);
                offset += consumed;
                buffer = Shift(buffer, consumed, limits);
            }
        }
        finally
        {
            buffer.Dispose();
        }

        if (offset == position.Offset && end < length && end - offset >= limits.MaxLineBytes)
        {
            throw new InvalidDataException($"An agent log line is larger than {limits.MaxLineBytes} bytes.");
        }

        var next = new ObservedPosition(offset, await ObservedBoundary.HashAsync(stream, offset, pool, cancellationToken));
        AgentsMetrics.ObservedBytesRead(offset - position.Offset);
        return new ObservedRead(next, restarted, end < length);
    }

    public async Task<long> ReadRangeAsync<TParser, TState>(
        string path, long start, int maxBytes, bool skipPartialFirstLine, TParser parser, TState state, List<AgentEvent> events, CancellationToken cancellationToken)
        where TParser : struct, IObservedLineParser<TState>
        where TState : IObservedState
    {
        await using var stream = OpenRead(path);
        var length = stream.Length;
        var end = Math.Min(length, start + maxBytes);
        if (start >= end)
        {
            return length;
        }

        var size = (int)(end - start);
        using var buffer = pool.Rent<byte>(size);
        stream.Seek(start, SeekOrigin.Begin);
        var memory = buffer.GetMemory(size)[..size];
        await stream.ReadExactlyAsync(memory, cancellationToken);
        buffer.Advance(size);
        var span = buffer.WrittenSpan;
        if (skipPartialFirstLine && start > 0)
        {
            var newline = span.IndexOf((byte)'\n');
            if (newline < 0)
            {
                return length;
            }

            span = span[(newline + 1)..];
        }

        if (end == length && span.Length > 0 && span[^1] != (byte)'\n')
        {
            ObservedLines.Parse(span, parser, state, events);
            parser.Parse(LastLine(span), state, events);
            return length;
        }

        ObservedLines.Parse(span, parser, state, events);
        return length;
    }

    private static ReadOnlySpan<byte> LastLine(ReadOnlySpan<byte> span)
    {
        var newline = span.LastIndexOf((byte)'\n');
        return newline < 0 ? span : span[(newline + 1)..];
    }

    private static FileStream OpenRead(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, bufferSize: 0, FileOptions.Asynchronous | FileOptions.SequentialScan);

    private IPooledBuffer<byte> Shift(IPooledBuffer<byte> buffer, int consumed, ObservedOptions limits)
    {
        if (consumed == 0)
        {
            return buffer.Length < limits.MaxLineBytes ? buffer : throw new InvalidDataException($"An agent log line is larger than {limits.MaxLineBytes} bytes.");
        }

        if (consumed == buffer.Length)
        {
            buffer.Clear();
            return buffer;
        }

        var rest = pool.Rent<byte>(Math.Max(limits.ChunkBytes, buffer.Length - consumed));
        rest.Append(buffer.WrittenSpan[consumed..]);
        buffer.Dispose();
        return rest;
    }
}
