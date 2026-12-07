using Laneforge.Core.Attachments;

namespace Laneforge.Host.Features.Attachments.Endpoints.DeleteAttachment;

internal sealed class DeleteAttachmentCommandHandler(AttachmentStore attachments) : ICommandHandler<DeleteAttachmentCommand>
{
    public ValueTask<Unit> Handle(DeleteAttachmentCommand command, CancellationToken cancellationToken)
    {
        attachments.DeleteStaged(command.AttachmentId);
        return ValueTask.FromResult(Unit.Value);
    }
}
