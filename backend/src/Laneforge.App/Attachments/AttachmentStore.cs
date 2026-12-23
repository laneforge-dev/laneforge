using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Blobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments.Get;
using Laneforge.App.Attachments.Models;
using Laneforge.App.Attachments.Persistence;
using Laneforge.App.Blobs;
using Laneforge.App.Persistence;

namespace Laneforge.App.Attachments;

[ScopedService]
internal sealed class AttachmentStore(
    IBlobStore blobs,
    AttachmentPaths paths,
    AttachmentCopy copy,
    TimeProvider timeProvider)
{
    public async Task<StagedAttachment> StageAsync(IUnitOfWork work, string? name, string? mediaType, Stream content, CancellationToken cancellationToken)
    {
        var fileName = AttachmentFileNames.Sanitize(name);
        var upload = Path.Combine(Directory.CreateDirectory(paths.Uploads).FullName, $"{Guid.NewGuid():N}.tmp");
        try
        {
            var copied = await copy.CopyLimitedAsync(content, upload, fileName, cancellationToken);
            if (copied.SizeBytes == 0)
            {
                throw AttachmentRejectedException.Empty(fileName);
            }

            await using (var stored = new FileStream(upload, FileMode.Open, FileAccess.Read, FileShare.Read, 1, FileOptions.Asynchronous))
            {
                await blobs.PutAsync(copied.BlobKey, stored, cancellationToken);
            }

            var staged = new StagedAttachment(Guid.NewGuid(), fileName, AttachmentMediaTypes.Resolve(mediaType, fileName), copied.SizeBytes, copied.BlobKey);
            work.Store.Attachments.Add(new AttachmentRecord
            {
                Id = staged.Id,
                BlobKey = staged.BlobKey,
                Name = staged.Name,
                MediaType = staged.MediaType,
                SizeBytes = staged.SizeBytes,
                CreatedAt = timeProvider.GetUtcNow()
            });
            return staged;
        }
        finally
        {
            BlobFiles.TryDelete(upload);
        }
    }

    public async Task<bool> DeleteStagedAsync(IUnitOfWork work, Guid attachmentId, CancellationToken cancellationToken)
    {
        var row = await work.Store.Attachments.FirstOrDefaultAsync(attachment => attachment.Id == attachmentId, cancellationToken);
        if (row is null || await work.Store.IsLinkedAsync(attachmentId, cancellationToken))
        {
            return false;
        }

        work.Store.Attachments.Remove(row);
        return true;
    }

    public async Task<IReadOnlyList<AgentAttachment>> CommitAsync(IUnitOfWork work, Guid sessionId, IReadOnlyList<Guid> attachmentIds, CancellationToken cancellationToken)
    {
        if (attachmentIds.Count == 0)
        {
            return [];
        }

        var ids = Distinct(attachmentIds);
        if (ids.Count > AttachmentLimits.MaxFilesPerMessage)
        {
            throw AttachmentRejectedException.TooMany();
        }

        var rows = await work.Store.InAsync(ids, cancellationToken);
        if (rows.Count != ids.Count || await work.Store.AnyOwnedBySessionOnlyAsync(ids, cancellationToken))
        {
            throw AttachmentRejectedException.NotFound();
        }

        long total = 0;
        foreach (var row in rows)
        {
            total += row.SizeBytes;
        }

        if (total > AttachmentLimits.MaxMessageBytes)
        {
            throw AttachmentRejectedException.MessageTooLarge();
        }

        var committed = new List<AgentAttachment>(ids.Count);
        var now = timeProvider.GetUtcNow();
        try
        {
            foreach (var id in ids)
            {
                var row = Find(rows, id);
                committed.Add(await MaterializeAsync(sessionId, row, cancellationToken));
                work.Store.SessionAttachments.Add(new SessionAttachmentRecord { SessionId = sessionId, AttachmentId = id });
                if (row.CommittedAt is null)
                {
                    row.CommittedAt = now;
                    work.Store.Attachments.Update(row);
                }
            }
        }
        catch
        {
            foreach (var id in ids)
            {
                BlobFiles.TryDeleteDirectory(paths.Folder(sessionId, id));
            }

            throw;
        }

        return committed;
    }

    public async Task<IReadOnlyList<AgentAttachment>> FindCommittedAsync(ILaneforgeStore store, Guid sessionId, IReadOnlyList<Guid> attachmentIds, CancellationToken cancellationToken)
    {
        if (attachmentIds.Count == 0)
        {
            return [];
        }

        var rows = await store.ForSession(sessionId).ToListAsync(cancellationToken);
        var found = new List<AgentAttachment>(attachmentIds.Count);
        foreach (var id in attachmentIds)
        {
            foreach (var row in rows)
            {
                if (row.Id == id)
                {
                    found.Add(ToAgent(sessionId, row));
                    break;
                }
            }
        }

        return found;
    }

    public void RemoveFolders(Guid sessionId, IReadOnlyList<AgentAttachment> attachments)
    {
        foreach (var attachment in attachments)
        {
            BlobFiles.TryDeleteDirectory(paths.Folder(sessionId, attachment.Id));
        }
    }

    public string SessionDirectory(Guid sessionId) => paths.Session(sessionId);

    public async Task<AttachmentContent?> OpenAsync(ILaneforgeStore store, Guid sessionId, Guid attachmentId, CancellationToken cancellationToken)
    {
        if (!await store.SessionAttachments.AnyAsync(link => link.SessionId == sessionId && link.AttachmentId == attachmentId, cancellationToken))
        {
            return null;
        }

        var row = await store.Attachments.FirstOrDefaultAsync(attachment => attachment.Id == attachmentId, cancellationToken);
        if (row is null || await blobs.OpenReadAsync(row.BlobKey, cancellationToken) is not { } content)
        {
            return null;
        }

        return new AttachmentContent(row.Name, row.MediaType, row.SizeBytes, AttachmentMediaTypes.IsNativeImage(row.MediaType), content);
    }

    public async Task<AttachmentContent?> OpenForTaskAsync(ILaneforgeStore store, Guid taskId, Guid attachmentId, CancellationToken cancellationToken)
    {
        if (!await store.TaskAttachments.AnyAsync(link => link.TaskId == taskId && link.AttachmentId == attachmentId, cancellationToken))
        {
            return null;
        }

        var row = await store.Attachments.FirstOrDefaultAsync(attachment => attachment.Id == attachmentId, cancellationToken);
        if (row is null || await blobs.OpenReadAsync(row.BlobKey, cancellationToken) is not { } content)
        {
            return null;
        }

        return new AttachmentContent(row.Name, row.MediaType, row.SizeBytes, AttachmentMediaTypes.IsNativeImage(row.MediaType), content);
    }

    public async Task DeleteSessionAsync(IUnitOfWork work, Guid sessionId, CancellationToken cancellationToken)
    {
        var links = await work.Store.SessionAttachments.Where(link => link.SessionId == sessionId).ToListAsync(cancellationToken);
        if (links.Count == 0)
        {
            return;
        }

        var ids = new List<Guid>(links.Count);
        foreach (var link in links)
        {
            ids.Add(link.AttachmentId);
            work.Store.SessionAttachments.Remove(link);
        }

        var keep = await work.Store.LinkedAnywhereExceptAsync(ids, sessionId, cancellationToken);
        foreach (var row in await work.Store.InAsync(ids, cancellationToken))
        {
            if (!keep.Contains(row.Id))
            {
                work.Store.Attachments.Remove(row);
            }
        }
    }

    public void RemoveSessionFolder(Guid sessionId) => BlobFiles.TryDeleteDirectory(paths.Session(sessionId));

    private async Task<AgentAttachment> MaterializeAsync(Guid sessionId, AttachmentRecord row, CancellationToken cancellationToken)
    {
        await using var content = await blobs.OpenReadAsync(row.BlobKey, cancellationToken) ?? throw AttachmentRejectedException.NotFound();
        Directory.CreateDirectory(paths.Folder(sessionId, row.Id));
        await copy.CopyAsync(content, paths.File(sessionId, row.Id, row.Name), cancellationToken);
        return ToAgent(sessionId, row);
    }

    private AgentAttachment ToAgent(Guid sessionId, AttachmentRecord row) =>
        new(row.Id, row.Name, paths.File(sessionId, row.Id, row.Name), row.MediaType, row.SizeBytes);

    private static List<Guid> Distinct(IReadOnlyList<Guid> ids)
    {
        var distinct = new List<Guid>(ids.Count);
        foreach (var id in ids)
        {
            if (!distinct.Contains(id))
            {
                distinct.Add(id);
            }
        }

        return distinct;
    }

    private static AttachmentRecord Find(IReadOnlyList<AttachmentRecord> rows, Guid id)
    {
        foreach (var row in rows)
        {
            if (row.Id == id)
            {
                return row;
            }
        }

        throw AttachmentRejectedException.NotFound();
    }
}
