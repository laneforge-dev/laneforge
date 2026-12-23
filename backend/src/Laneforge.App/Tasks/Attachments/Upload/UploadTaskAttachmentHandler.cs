using Laneforge.App.Attachments;
using Laneforge.Contracts.Tasks.Responses;
using Mediator;

namespace Laneforge.App.Tasks.Attachments.Upload;

internal sealed class UploadTaskAttachmentHandler(TaskAttachmentAdder adder) : ICommandHandler<UploadTaskAttachmentCommand, UploadTaskAttachmentResponse>
{
    public async ValueTask<UploadTaskAttachmentResponse> Handle(UploadTaskAttachmentCommand command, CancellationToken cancellationToken)
    {
        if (command.ContentLength > AttachmentLimits.MaxFileBytes)
        {
            throw AttachmentRejectedException.TooLarge(AttachmentFileNames.Sanitize(command.Name));
        }

        return await adder.AddAsync(command.TaskId, command.Name, command.MediaType, command.Content, null, inline: false, cancellationToken);
    }
}
