namespace Laneforge.App.Attachments;

internal sealed record StagedAttachment(Guid Id, string Name, string MediaType, long SizeBytes, string BlobKey)
{
    public bool IsImage => AttachmentMediaTypes.IsNativeImage(MediaType);
}
