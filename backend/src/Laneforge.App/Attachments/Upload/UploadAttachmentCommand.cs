using Laneforge.Contracts.Attachments.Responses;
using Mediator;

namespace Laneforge.App.Attachments.Upload;

public sealed record UploadAttachmentCommand(string? Name, string? MediaType, long? ContentLength, Stream Content) : ICommand<UploadAttachmentResponse>
{
    public const long MaxFileBytes = AttachmentLimits.MaxFileBytes;
}
