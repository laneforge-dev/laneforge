using Laneforge.Core.Attachments;

namespace Laneforge.Host.Features.Attachments.Endpoints.DeleteAttachment;

internal sealed class DeleteAttachmentCommandHandler(AttachmentStore attachments) : ICommandHandler<DeleteAttachmentCommand>
{
    public async ValueTask<Unit> Handle(DeleteAttachmentCommand command, CancellationToken cancellationToken)
    {
        await attachments.DeleteStagedAsync(command.AttachmentId, cancellationToken);
        return Unit.Value;
    }
}
