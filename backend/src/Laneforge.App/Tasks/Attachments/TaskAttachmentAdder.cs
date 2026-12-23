using Laneforge.App.Abstraction.Attachments;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments;
using Laneforge.App.Tasks.Persistence;
using Laneforge.Contracts.Tasks.Models;
using Laneforge.Contracts.Tasks.Responses;

namespace Laneforge.App.Tasks.Attachments;

[ScopedService]
internal sealed class TaskAttachmentAdder(
    ILaneforgeStore store,
    IUnitOfWorkFactory units,
    AttachmentStore attachments,
    IAttachmentLinks links,
    TaskEditor editor)
{
    public async Task<UploadTaskAttachmentResponse> AddAsync(Guid taskId, string? name, string? mediaType, Stream content, Guid? sessionId, bool inline, CancellationToken cancellationToken)
    {
        TaskEditor.RequireActive(await store.Tasks.GetAsync(taskId, cancellationToken));
        StagedAttachment staged;
        await using (var work = units.Begin())
        {
            staged = await attachments.StageAsync(work, name, mediaType, content, cancellationToken);
            await work.CommitAsync(cancellationToken);
        }

        var task = await editor.EditAsync(taskId, null, sessionId, async (work, task, _, token) =>
        {
            TaskEditor.RequireActive(task);
            await links.LinkToTaskAsync(work, task.Id, staged.Id, token);
            if (inline)
            {
                task.Description = TaskAttachmentReferences.Append(task.Description, staged.Name, staged.Id, staged.IsImage);
            }

            return true;
        }, cancellationToken);
        return new UploadTaskAttachmentResponse(new TaskAttachmentContract(staged.Id, staged.Name, staged.MediaType, staged.SizeBytes), task);
    }
}
