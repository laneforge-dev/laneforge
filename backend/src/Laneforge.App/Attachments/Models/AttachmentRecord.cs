namespace Laneforge.App.Attachments.Models;

[StoreTable("attachments")]
internal sealed class AttachmentRecord
{
    public Guid Id { get; set; }

    [StoreIndex]
    public string BlobKey { get; set; } = "";

    public string Name { get; set; } = "";

    public string MediaType { get; set; } = "";

    public long SizeBytes { get; set; }

    [StoreIndex]
    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? CommittedAt { get; set; }
}
