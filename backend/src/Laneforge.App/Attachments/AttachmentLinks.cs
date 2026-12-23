using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Attachments;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments.Models;
using Laneforge.App.Attachments.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Persistence;

namespace Laneforge.App.Attachments;

[ScopedService(typeof(IAttachmentLinks))]
internal sealed class AttachmentLinks(AttachmentStore attachments) : IAttachmentLinks
{
    public Task<IReadOnlyList<AgentAttachment>> LinkToSessionAsync(IUnitOfWork work, Guid sessionId, IReadOnlyList<Guid> attachmentIds, CancellationToken cancellationToken) =>
        attachments.CommitAsync(work, sessionId, attachmentIds, cancellationToken);

    public async Task LinkToTaskAsync(IUnitOfWork work, Guid taskId, Guid attachmentId, CancellationToken cancellationToken)
    {
        if (!await work.Store.Attachments.AnyAsync(attachment => attachment.Id == attachmentId, cancellationToken))
        {
            throw new AttachmentNotFoundException(attachmentId);
        }

        if (await work.Store.TaskAttachments.AnyAsync(link => link.TaskId == taskId && link.AttachmentId == attachmentId, cancellationToken))
        {
            return;
        }

        work.Store.TaskAttachments.Add(new TaskAttachmentRecord { TaskId = taskId, AttachmentId = attachmentId });
    }

    public async Task<bool> UnlinkFromTaskAsync(IUnitOfWork work, Guid taskId, Guid attachmentId, CancellationToken cancellationToken)
    {
        var link = await work.Store.TaskAttachments.FirstOrDefaultAsync(row => row.TaskId == taskId && row.AttachmentId == attachmentId, cancellationToken);
        if (link is null)
        {
            return false;
        }

        work.Store.TaskAttachments.Remove(link);
        return true;
    }

    public async Task<IReadOnlyList<LinkedAttachment>> ListForTaskAsync(ILaneforgeStore store, Guid taskId, CancellationToken cancellationToken)
    {
        var rows = await store.ForTask(taskId).ToListAsync(cancellationToken);
        var result = new List<LinkedAttachment>(rows.Count);
        foreach (var row in rows)
        {
            result.Add(Mapper.Map(row));
        }

        return result;
    }
}
