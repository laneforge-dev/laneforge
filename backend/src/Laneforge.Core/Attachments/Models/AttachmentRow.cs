namespace Laneforge.Core.Attachments.Models;

internal sealed class AttachmentRow
{
    public string Id { get; set; } = "";

    public string BlobKey { get; set; } = "";

    public string Name { get; set; } = "";

    public string MediaType { get; set; } = "";

    public long SizeBytes { get; set; }

    public StagedAttachment ToStaged() => new(Guid.Parse(Id), Name, MediaType, SizeBytes, BlobKey);
}
