using System.Runtime.InteropServices;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Blobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Blobs;
using Laneforge.App.Media.Models;
using Laneforge.App.Media.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.Persistence;
using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.App.Media;

[ScopedService]
internal sealed partial class SessionMediaRegistry(IBlobStore blobs, IBufferPool pool, TimeProvider timeProvider, ILogger<SessionMediaRegistry> logger)
{
    private const string DefaultImageName = "image";

    public async Task<IReadOnlyList<PreparedMediaCapture>> PrepareAsync(IReadOnlyList<AgentMediaCapture> captures, CancellationToken cancellationToken)
    {
        if (captures.Count == 0)
        {
            return [];
        }

        var prepared = new List<PreparedMediaCapture>(captures.Count);
        foreach (var capture in captures)
        {
            try
            {
                if (await PrepareAsync(capture, cancellationToken) is { } item)
                {
                    prepared.Add(item);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                LogCaptureFailed(capture.Name, exception);
            }
        }

        return prepared;
    }

    public async Task<SessionMediaBatch> BeginAsync(IUnitOfWork work, AgentSessionRecord session, CancellationToken cancellationToken)
    {
        var rows = await work.Store.SessionMedia.ForSession(session.Id).ToListAsync(cancellationToken);
        var next = await work.Store.AgentEvents.NextSequenceAsync(session.Id, cancellationToken);
        return new SessionMediaBatch(work, session, next, [.. rows], timeProvider.GetUtcNow());
    }

    public async Task<MediaPage> ListAsync(ILaneforgeStore store, Guid sessionId, MediaQuery query, CancellationToken cancellationToken)
    {
        var rows = await store.SessionMedia.ForSession(sessionId).ToListAsync(cancellationToken);
        return MediaListing.Page(rows, query);
    }

    public Task<SessionMediaRecord?> FindAsync(ILaneforgeStore store, Guid sessionId, Guid mediaId, CancellationToken cancellationToken) =>
        store.SessionMedia.ForSession(sessionId).FirstOrDefaultAsync(media => media.Id == mediaId, cancellationToken);

    private async Task<PreparedMediaCapture?> PrepareAsync(AgentMediaCapture capture, CancellationToken cancellationToken)
    {
        var path = MediaPaths.Normalize(capture.Path);
        if (capture.Kind == AgentMediaKind.Image)
        {
            if (!capture.Content.IsEmpty)
            {
                return await PrepareImageAsync(capture, path, capture.Content, cancellationToken);
            }

            if (path is null || !File.Exists(path))
            {
                return null;
            }

            using var buffer = await ReadAsync(path, cancellationToken);
            return await PrepareImageAsync(capture, path, buffer.Written, cancellationToken);
        }

        if (path is null)
        {
            return null;
        }

        var file = new FileInfo(path);
        var fileName = NameOf(capture, path) ?? path;
        return new PreparedMediaCapture(capture, fileName, MediaTypes.ForFile(capture.MediaType, fileName), null, path, file.Exists ? file.Length : null, null);
    }

    private async Task<PreparedMediaCapture> PrepareImageAsync(AgentMediaCapture capture, string? path, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        var name = NameOf(capture, path) ?? DefaultImageName;
        var blobId = BlobKeys.Compute(content.Span);
        if (!await blobs.ExistsAsync(blobId, cancellationToken))
        {
            await using var stream = OpenStream(content);
            await blobs.PutAsync(blobId, stream, cancellationToken);
        }

        return new PreparedMediaCapture(capture, name, MediaTypes.ForImage(capture.MediaType, name, content.Span), blobId, path, content.Length, null);
    }

    private async Task<IPooledBuffer<byte>> ReadAsync(string path, CancellationToken cancellationToken)
    {
        await using var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1, FileOptions.Asynchronous);
        var length = (int)Math.Min(source.Length, int.MaxValue);
        var buffer = pool.Rent<byte>(length);
        try
        {
            while (true)
            {
                var memory = buffer.GetMemory(Math.Max(1, length - buffer.Length));
                var read = await source.ReadAsync(memory, cancellationToken);
                if (read == 0)
                {
                    return buffer;
                }

                buffer.Advance(read);
            }
        }
        catch
        {
            buffer.Dispose();
            throw;
        }
    }

    private static MemoryStream OpenStream(ReadOnlyMemory<byte> content) =>
        MemoryMarshal.TryGetArray(content, out var segment) && segment.Array is not null
            ? new MemoryStream(segment.Array, segment.Offset, segment.Count, writable: false)
            : new MemoryStream(content.ToArray(), writable: false);

    private static string? NameOf(AgentMediaCapture capture, string? path)
    {
        if (!string.IsNullOrWhiteSpace(capture.Name))
        {
            return capture.Name;
        }

        return path is null ? null : Path.GetFileName(path) is { Length: > 0 } fileName ? fileName : null;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Storing the media {Name} failed")]
    private partial void LogCaptureFailed(string name, Exception exception);
}
