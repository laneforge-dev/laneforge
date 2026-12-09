using Laneforge.Core.Media.Events;
using Laneforge.Core.Media.Models;

namespace Laneforge.Core.Media;

internal sealed class SessionMediaBatch(
    Guid sessionId,
    long nextEventSequence,
    List<SessionMediaRecord> rows,
    ILaneforgeDatabase database,
    IEventCollection events,
    DateTimeOffset now)
{
    private readonly HashSet<SessionMediaRecord> _added = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<SessionMediaRecord> _changed = new(ReferenceEqualityComparer.Instance);

    public long NextEventSequence { get; } = nextEventSequence;

    public IReadOnlyList<MediaReference> Register(long eventSequence, IReadOnlyList<PreparedMediaCapture> captures)
    {
        List<MediaReference> references = [];
        foreach (var capture in captures)
        {
            if (Apply(eventSequence, capture) is not { } row)
            {
                continue;
            }

            var reference = row.ToReference(capture.Capture.Line, capture.Capture.Caption);
            if (!references.Any(existing => existing.Id == reference.Id && existing.Line == reference.Line))
            {
                references.Add(reference);
            }
        }

        return references;
    }

    public void Complete()
    {
        foreach (var row in rows)
        {
            if (_added.Contains(row))
            {
                database.SessionMedia.Add(row);
            }
            else if (_changed.Contains(row))
            {
                database.SessionMedia.Update(row);
            }
            else
            {
                continue;
            }

            events.AddEvent(new SessionMediaChanged(row.ToModel()));
        }

        _added.Clear();
        _changed.Clear();
    }

    private SessionMediaRecord? Apply(long eventSequence, PreparedMediaCapture prepared)
    {
        var capture = prepared.Capture;
        if (capture.MediaId is { } mediaId)
        {
            var linked = rows.FirstOrDefault(row => row.Id == mediaId);
            if (linked is not null)
            {
                Change(linked, row => Merge(row, capture.Source, eventSequence));
            }

            return linked;
        }

        if (prepared.BlobKey is { } blobKey)
        {
            return ApplyImage(eventSequence, prepared, blobKey);
        }

        return prepared.Path is { } path ? ApplyFile(eventSequence, prepared, path) : null;
    }

    private SessionMediaRecord ApplyImage(long eventSequence, PreparedMediaCapture prepared, string blobKey)
    {
        var image = rows.FirstOrDefault(row => string.Equals(row.BlobKey, blobKey, StringComparison.Ordinal));
        var holder = FindByPath(prepared.Path);
        if (image is null && holder is { BlobKey: null })
        {
            image = holder;
        }

        image ??= Add(MediaKind.Image, eventSequence);
        var path = holder is null || ReferenceEquals(holder, image) ? prepared.Path ?? image.Path : image.Path;
        Change(image, row =>
        {
            row.Kind = MediaKind.Image.ToText();
            row.BlobKey = blobKey;
            row.Name = prepared.Name;
            row.MediaType = prepared.MediaType;
            row.SizeBytes = prepared.SizeBytes;
            row.Path = path;
            row.Caption = prepared.Capture.Caption ?? row.Caption;
            Merge(row, prepared.Capture.Source, eventSequence);
        });
        return image;
    }

    private SessionMediaRecord ApplyFile(long eventSequence, PreparedMediaCapture prepared, string path)
    {
        var file = FindByPath(path);
        if (file is { BlobKey: not null })
        {
            Change(file, row =>
            {
                row.Caption = prepared.Capture.Caption ?? row.Caption;
                Merge(row, prepared.Capture.Source, eventSequence);
            });
            return file;
        }

        file ??= Add(MediaKind.File, eventSequence);
        Change(file, row =>
        {
            row.Name = prepared.Name;
            row.MediaType = prepared.MediaType;
            row.SizeBytes = prepared.SizeBytes ?? row.SizeBytes;
            row.Path = path;
            row.Caption = prepared.Capture.Caption ?? row.Caption;
            Merge(row, prepared.Capture.Source, eventSequence);
        });
        return file;
    }

    private SessionMediaRecord? FindByPath(string? path) =>
        path is null ? null : rows.FirstOrDefault(row => row.Path is not null && MediaPaths.Comparer.Equals(row.Path, path));

    private SessionMediaRecord Add(MediaKind kind, long eventSequence)
    {
        var row = new SessionMediaRecord
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            Kind = kind.ToText(),
            EventSequence = eventSequence,
            CreatedAt = now,
            UpdatedAt = now
        };
        rows.Add(row);
        _added.Add(row);
        return row;
    }

    private void Change(SessionMediaRecord row, Action<SessionMediaRecord> change)
    {
        var before = row.ToModel();
        change(row);
        if (row.ToModel() == before)
        {
            return;
        }

        row.UpdatedAt = now;
        _changed.Add(row);
    }

    private static void Merge(SessionMediaRecord row, MediaSources source, long eventSequence)
    {
        row.Sources |= (int)source;
        row.EventSequence = Math.Max(row.EventSequence, eventSequence);
    }
}
