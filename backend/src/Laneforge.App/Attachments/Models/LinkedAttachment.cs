namespace Laneforge.App.Attachments.Models;

internal sealed record LinkedAttachment(Guid Id, string Name, string MediaType, long SizeBytes, DateTimeOffset CreatedAt)
{
    public bool IsImage => AttachmentMediaTypes.IsNativeImage(MediaType);
}
