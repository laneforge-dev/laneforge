namespace Laneforge.Core.Attachments.Models;

internal sealed record StagedAttachment(Guid Id, string Name, string MediaType, long SizeBytes, string BlobKey)
{
    public AttachmentKind Kind => AttachmentMediaTypes.IsNativeImage(MediaType) ? AttachmentKind.Image : AttachmentKind.File;
}
