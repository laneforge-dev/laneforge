using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments.Exceptions;
using Laneforge.App.Attachments.Models;
using Laneforge.App.Persistence;

namespace Laneforge.App.Attachments;

[ScopedService]
internal sealed class AttachmentStore(ILaneforgeStore store, AttachmentPaths paths, TimeProvider time)
{
    public async Task<IReadOnlyList<StagedAttachment>> ResolveStagedAsync(IReadOnlyList<Guid> attachmentIds, CancellationToken cancellationToken)
    {
        if (attachmentIds.Count == 0)
        {
            return [];
        }

        var staged = new List<StagedAttachment>(attachmentIds.Count);
        foreach (var id in attachmentIds)
        {
            var record = await store.Attachments.FirstOrDefaultAsync(attachment => attachment.Id == id, cancellationToken);
            if (record is null || record.SessionId is not null)
            {
                throw new AttachmentNotFoundException(id);
            }

            staged.Add(new StagedAttachment(record.Id, record.Name, record.MediaType, record.SizeBytes, paths.StagedFile(record.BlobKey)));
        }

        return staged;
    }

    public async Task<IReadOnlyList<AgentAttachment>> CommitAsync(IUnitOfWork work, Guid sessionId, IReadOnlyList<StagedAttachment> staged, CancellationToken cancellationToken)
    {
        if (staged.Count == 0)
        {
            return [];
        }

        var now = time.GetUtcNow();
        var committed = new List<AgentAttachment>(staged.Count);
        foreach (var attachment in staged)
        {
            var record = await store.Attachments.FirstOrDefaultAsync(row => row.Id == attachment.Id, cancellationToken)
                         ?? throw new AttachmentNotFoundException(attachment.Id);
            var folder = paths.AttachmentFolder(sessionId, attachment.Id);
            Directory.CreateDirectory(folder);
            var target = Path.Combine(folder, attachment.Name);
            if (File.Exists(attachment.Path))
            {
                File.Copy(attachment.Path, target, true);
            }

            record.SessionId = sessionId;
            record.CommittedAt = now;
            work.Store.Attachments.Update(record);
            committed.Add(new AgentAttachment(attachment.Id, attachment.Name, target, attachment.MediaType, attachment.SizeBytes));
        }

        return committed;
    }

    public async Task<IReadOnlyList<AgentAttachment>> FindCommittedAsync(Guid sessionId, IReadOnlyList<Guid> attachmentIds, CancellationToken cancellationToken)
    {
        if (attachmentIds.Count == 0)
        {
            return [];
        }

        var rows = await store.Attachments.Where(attachment => attachment.SessionId == sessionId).ToListAsync(cancellationToken);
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

    public void RemoveFolders(Guid sessionId, IReadOnlyList<StagedAttachment> staged)
    {
        foreach (var attachment in staged)
        {
            var folder = paths.AttachmentFolder(sessionId, attachment.Id);
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }

    public string SessionDirectory(Guid sessionId) => paths.SessionFolder(sessionId);

    public async Task DeleteSessionAsync(IUnitOfWork work, Guid sessionId, CancellationToken cancellationToken)
    {
        foreach (var row in await store.Attachments.Where(attachment => attachment.SessionId == sessionId).ToListAsync(cancellationToken))
        {
            work.Store.Attachments.Remove(row);
        }
    }

    public void RemoveSessionFolder(Guid sessionId)
    {
        var folder = paths.SessionFolder(sessionId);
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }
    }

    private AgentAttachment ToAgent(Guid sessionId, AttachmentRecord row) =>
        new(row.Id, row.Name, Path.Combine(paths.AttachmentFolder(sessionId, row.Id), row.Name), row.MediaType, row.SizeBytes);
}
