using Laneforge.App.Attachments;
using Laneforge.Contracts.Tasks.Responses;
using Mediator;

namespace Laneforge.App.Tasks.Attachments.Upload;

public sealed record UploadTaskAttachmentCommand(Guid TaskId, string? Name, string? MediaType, long? ContentLength, Stream Content) : ICommand<UploadTaskAttachmentResponse>
{
    public const long MaxFileBytes = AttachmentLimits.MaxFileBytes;
}
