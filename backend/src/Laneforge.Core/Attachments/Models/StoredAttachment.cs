namespace Laneforge.Core.Attachments.Models;

internal sealed record StoredAttachment(Guid Id, string Name, string MediaType, long SizeBytes, string FilePath)
{
    public AttachmentKind Kind => AttachmentMediaTypes.IsNativeImage(MediaType) ? AttachmentKind.Image : AttachmentKind.File;

    public AttachmentReference ToReference(AttachmentDelivery delivery) => new(Id, Name, MediaType, SizeBytes, delivery);
}
