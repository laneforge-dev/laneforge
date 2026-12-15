using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Media.Mapping;
using Laneforge.App.Media.Models;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.Media;

internal sealed class SessionMediaBatch(IUnitOfWork work, AgentSessionRecord session, long nextEventSequence, List<SessionMediaRecord> rows, DateTimeOffset now)
{
    private readonly HashSet<SessionMediaRecord> _added = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<SessionMediaRecord> _changed = new(ReferenceEqualityComparer.Instance);

    public long NextEventSequence { get; } = nextEventSequence;

    public IReadOnlyList<MediaReference> Register(long eventSequence, IReadOnlyList<PreparedMediaCapture> captures)
    {
        if (captures.Count == 0)
        {
            return [];
        }

        var references = new List<MediaReference>(captures.Count);
        foreach (var capture in captures)
        {
            if (Apply(eventSequence, capture) is not { } row)
            {
                continue;
            }

            var reference = ToReference(row, capture.Capture.Line, capture.Capture.Caption);
            if (!Contains(references, reference))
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
                work.Store.SessionMedia.Add(row);
            }
            else if (_changed.Contains(row))
            {
                work.Store.SessionMedia.Update(row);
            }
            else
            {
                continue;
            }

            work.Events.Publish(new AgentMediaUpdatedEvent(session.Id, session.LaneId, MediaMapper.ToContract(row)));
        }

        _added.Clear();
        _changed.Clear();
    }

    private SessionMediaRecord? Apply(long eventSequence, PreparedMediaCapture prepared)
    {
        if (prepared.MediaId is { } mediaId)
        {
            var linked = FindById(mediaId);
            if (linked is not null)
            {
                var before = SessionMediaSnapshot.Of(linked);
                Merge(linked, prepared.Capture.Source, eventSequence);
                Track(linked, before);
            }

            return linked;
        }

        if (prepared.BlobId is { } blobId)
        {
            return ApplyImage(eventSequence, prepared, blobId);
        }

        return prepared.Path is { } path ? ApplyFile(eventSequence, prepared, path) : null;
    }

    private SessionMediaRecord ApplyImage(long eventSequence, PreparedMediaCapture prepared, string blobId)
    {
        var image = FindByBlob(blobId);
        var holder = FindByPath(prepared.Path);
        if (image is null && holder is { BlobId: null })
        {
            image = holder;
        }

        image ??= Add(AgentMediaKindContract.Image, eventSequence);
        var path = holder is null || ReferenceEquals(holder, image) ? prepared.Path ?? image.Path : image.Path;
        var before = SessionMediaSnapshot.Of(image);
        image.Kind = AgentMediaKindContract.Image;
        image.BlobId = blobId;
        image.Name = prepared.Name;
        image.MediaType = prepared.MediaType;
        image.SizeBytes = prepared.SizeBytes;
        image.Path = path;
        image.Caption = prepared.Capture.Caption ?? image.Caption;
        Merge(image, prepared.Capture.Source, eventSequence);
        Track(image, before);
        return image;
    }

    private SessionMediaRecord ApplyFile(long eventSequence, PreparedMediaCapture prepared, string path)
    {
        var file = FindByPath(path);
        if (file is { BlobId: not null })
        {
            var linkedBefore = SessionMediaSnapshot.Of(file);
            file.Caption = prepared.Capture.Caption ?? file.Caption;
            Merge(file, prepared.Capture.Source, eventSequence);
            Track(file, linkedBefore);
            return file;
        }

        file ??= Add(AgentMediaKindContract.File, eventSequence);
        var before = SessionMediaSnapshot.Of(file);
        file.Name = prepared.Name;
        file.MediaType = prepared.MediaType;
        file.SizeBytes = prepared.SizeBytes ?? file.SizeBytes;
        file.Path = path;
        file.Caption = prepared.Capture.Caption ?? file.Caption;
        Merge(file, prepared.Capture.Source, eventSequence);
        Track(file, before);
        return file;
    }

    private SessionMediaRecord? FindById(Guid id)
    {
        foreach (var row in rows)
        {
            if (row.Id == id)
            {
                return row;
            }
        }

        return null;
    }

    private SessionMediaRecord? FindByBlob(string blobId)
    {
        foreach (var row in rows)
        {
            if (string.Equals(row.BlobId, blobId, StringComparison.Ordinal))
            {
                return row;
            }
        }

        return null;
    }

    private SessionMediaRecord? FindByPath(string? path)
    {
        if (path is null)
        {
            return null;
        }

        foreach (var row in rows)
        {
            if (row.Path is not null && MediaPaths.Comparer.Equals(row.Path, path))
            {
                return row;
            }
        }

        return null;
    }

    private SessionMediaRecord Add(AgentMediaKindContract kind, long eventSequence)
    {
        var row = new SessionMediaRecord
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            Kind = kind,
            EventSequence = eventSequence,
            CreatedAt = now,
            UpdatedAt = now
        };
        rows.Add(row);
        _added.Add(row);
        return row;
    }

    private void Track(SessionMediaRecord row, SessionMediaSnapshot before)
    {
        if (SessionMediaSnapshot.Of(row) == before)
        {
            return;
        }

        row.UpdatedAt = now;
        _changed.Add(row);
    }

    private static void Merge(SessionMediaRecord row, AgentMediaSources source, long eventSequence)
    {
        row.Sources |= (int)source;
        row.EventSequence = Math.Max(row.EventSequence, eventSequence);
    }

    private static MediaReference ToReference(SessionMediaRecord row, int? line, string? caption) =>
        new(row.Id, row.Kind, (AgentMediaSources)row.Sources, row.Name, row.MediaType, row.SizeBytes, row.Path, caption ?? row.Caption, line);

    private static bool Contains(List<MediaReference> references, MediaReference reference)
    {
        foreach (var existing in references)
        {
            if (existing.Id == reference.Id && existing.Line == reference.Line)
            {
                return true;
            }
        }

        return false;
    }
}
