using Laneforge.Contracts.Features.Attachments.Endpoints.UploadAttachment;
using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Models;

namespace Laneforge.Host.Features.Attachments.Endpoints.UploadAttachment;

internal sealed class UploadAttachmentCommandHandler(AttachmentStore attachments)
    : ICommandHandler<UploadAttachmentCommand, UploadAttachmentResponse>
{
    public async ValueTask<UploadAttachmentResponse> Handle(UploadAttachmentCommand command, CancellationToken cancellationToken)
    {
        var staged = await attachments.StageAsync(command.Name, command.MediaType, command.Content, cancellationToken);
        return new UploadAttachmentResponse(
            staged.Id,
            staged.Name,
            staged.MediaType,
            staged.SizeBytes,
            staged.Kind == AttachmentKind.Image ? AgentAttachmentKindContract.Image : AgentAttachmentKindContract.File);
    }
}
