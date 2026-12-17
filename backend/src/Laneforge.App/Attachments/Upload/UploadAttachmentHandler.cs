using Laneforge.App.Abstraction.Persistence;
using Laneforge.Contracts.Attachments.Responses;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Attachments.Upload;

internal sealed class UploadAttachmentHandler(AttachmentStore attachments, IUnitOfWorkFactory units)
    : ICommandHandler<UploadAttachmentCommand, UploadAttachmentResponse>
{
    public async ValueTask<UploadAttachmentResponse> Handle(UploadAttachmentCommand command, CancellationToken cancellationToken)
    {
        if (command.ContentLength > AttachmentLimits.MaxFileBytes)
        {
            throw AttachmentRejectedException.TooLarge(AttachmentFileNames.Sanitize(command.Name));
        }

        await using var work = units.Begin();
        var staged = await attachments.StageAsync(work, command.Name, command.MediaType, command.Content, cancellationToken);
        await work.CommitAsync(cancellationToken);
        return new UploadAttachmentResponse(
            staged.Id,
            staged.Name,
            staged.MediaType,
            staged.SizeBytes,
            staged.IsImage ? AgentAttachmentKindContract.Image : AgentAttachmentKindContract.File);
    }
}
