using System.Security.Cryptography;
using Laneforge.Core.Abstraction.Blobs;
using Laneforge.Core.Abstraction.Media;
using Laneforge.Core.Media.Models;
using Laneforge.Core.Store.Exceptions;
using Laneforge.Core.Store.Queries;
using Microsoft.Extensions.Logging;

namespace Laneforge.Core.Media;

[ScopedService(typeof(ISessionMediaRegistry), asSelf: true)]
internal sealed partial class SessionMediaRegistry(
    ILaneforgeDatabase database,
    IBlobStore blobs,
    IEventCollection events,
    TimeProvider timeProvider,
    ILogger<SessionMediaRegistry> logger) : ISessionMediaRegistry
{
    private const string DefaultImageName = "image";

    public async Task<IReadOnlyList<MediaReference>> RegisterAsync(
        Guid sessionId,
        long eventSequence,
        IReadOnlyList<MediaCapture> captures,
        CancellationToken cancellationToken)
    {
        var prepared = await PrepareAsync(captures, cancellationToken);
        if (prepared.Count == 0)
        {
            return [];
        }

        try
        {
            return await RegisterPreparedAsync(sessionId, eventSequence, prepared, cancellationToken);
        }
        catch (StoreConflictException)
        {
            return await RegisterPreparedAsync(sessionId, eventSequence, prepared, cancellationToken);
        }
    }

    public async Task<MediaPage> ListAsync(Guid sessionId, MediaQuery query, CancellationToken cancellationToken)
    {
        var rows = await database.SessionMedia.Where(row => row.SessionId == sessionId).ToListAsync(cancellationToken);
        List<SessionMedia> media = new(rows.Count);
        foreach (var row in rows)
        {
            media.Add(row.ToModel());
        }

        return MediaListing.Page(media, query);
    }

    public async Task<SessionMedia?> FindAsync(Guid sessionId, Guid mediaId, CancellationToken cancellationToken) =>
        (await database.SessionMedia.FirstOrDefaultAsync(
            row => row.Id == mediaId && row.SessionId == sessionId,
            cancellationToken))?.ToModel();

    public async Task<IReadOnlyList<PreparedMediaCapture>> PrepareAsync(
        IReadOnlyList<MediaCapture>? captures,
        CancellationToken cancellationToken)
    {
        if (captures is not { Count: > 0 })
        {
            return [];
        }

        List<PreparedMediaCapture> prepared = [];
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

    public async Task<SessionMediaBatch> BeginAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var rows = await database.SessionMedia.Where(row => row.SessionId == sessionId).ToListAsync(cancellationToken);
        var latest = await database.AgentEvents.LatestForSession(sessionId, 0, 1).ToListAsync(cancellationToken);
        return new SessionMediaBatch(
            sessionId,
            (latest.Count > 0 ? latest[0].Sequence : 0) + 1,
            [.. rows],
            database,
            events,
            timeProvider.GetUtcNow());
    }

    private async Task<IReadOnlyList<MediaReference>> RegisterPreparedAsync(
        Guid sessionId,
        long eventSequence,
        IReadOnlyList<PreparedMediaCapture> prepared,
        CancellationToken cancellationToken)
    {
        var batch = await BeginAsync(sessionId, cancellationToken);
        var references = batch.Register(eventSequence, prepared);
        batch.Complete();
        await database.SaveChangesAsync(cancellationToken);
        return references;
    }

    private async Task<PreparedMediaCapture?> PrepareAsync(MediaCapture capture, CancellationToken cancellationToken)
    {
        if (capture.MediaId is not null)
        {
            return new PreparedMediaCapture(capture, capture.Name, MediaTypes.Unknown);
        }

        var path = MediaPaths.Normalize(capture.Path);
        if (capture.Kind == MediaKind.Image)
        {
            var content = capture.Content
                          ?? (path is not null && File.Exists(path) ? await File.ReadAllBytesAsync(path, cancellationToken) : null);
            if (content is null)
            {
                return null;
            }

            var name = NameOf(capture, path) ?? DefaultImageName;
            var blobKey = Convert.ToHexStringLower(SHA256.HashData(content));
            if (!await blobs.ExistsAsync(blobKey, cancellationToken))
            {
                await using var stream = new MemoryStream(content, writable: false);
                await blobs.PutAsync(blobKey, stream, cancellationToken);
            }

            return new PreparedMediaCapture(
                capture,
                name,
                MediaTypes.ForImage(capture.MediaType, name, content),
                blobKey,
                path,
                content.LongLength);
        }

        if (path is null)
        {
            return null;
        }

        var file = new FileInfo(path);
        var fileName = NameOf(capture, path) ?? path;
        return new PreparedMediaCapture(
            capture,
            fileName,
            MediaTypes.ForFile(capture.MediaType, fileName),
            Path: path,
            SizeBytes: file.Exists ? file.Length : null);
    }

    private static string? NameOf(MediaCapture capture, string? path)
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
