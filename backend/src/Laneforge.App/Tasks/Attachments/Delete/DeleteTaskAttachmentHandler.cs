using Laneforge.App.Abstraction.Attachments;
using Laneforge.App.Attachments;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Attachments.Delete;

internal sealed class DeleteTaskAttachmentHandler(TaskEditor editor, IAttachmentLinks links) : ICommandHandler<DeleteTaskAttachmentCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(DeleteTaskAttachmentCommand command, CancellationToken cancellationToken) =>
        await editor.EditAsync(command.TaskId, null, null, async (work, task, _, token) =>
        {
            TaskEditor.RequireActive(task);
            if (!await links.UnlinkFromTaskAsync(work, task.Id, command.AttachmentId, token))
            {
                throw new AttachmentNotFoundException(command.AttachmentId);
            }

            task.Description = TaskAttachmentReferences.Remove(task.Description, command.AttachmentId);
            return true;
        }, cancellationToken);
}
