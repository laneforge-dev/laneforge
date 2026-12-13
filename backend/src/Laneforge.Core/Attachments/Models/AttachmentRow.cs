using Laneforge.Core.Store.Models;
using Laneforge.Generators;

namespace Laneforge.Core.Attachments.Models;

[StoreTable("attachments")]
[StoreForeignKey(nameof(SessionId), typeof(AgentSession), OnDelete = StoreDelete.Cascade)]
[StoreIndex(nameof(SessionId))]
[StoreIndex(nameof(BlobKey))]
internal sealed class AttachmentRow
{
    public AttachmentRow()
    {
    }

    [StoreKey]
    public string Id { get; set; } = "";

    public Guid? SessionId { get; set; }

    public string BlobKey { get; set; } = "";

    public string Name { get; set; } = "";

    public string MediaType { get; set; } = "";

    public long SizeBytes { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? CommittedAt { get; set; }

    public StagedAttachment ToStaged() => new(Guid.Parse(Id), Name, MediaType, SizeBytes, BlobKey);
}
