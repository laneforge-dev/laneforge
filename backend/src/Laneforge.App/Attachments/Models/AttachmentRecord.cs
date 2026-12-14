using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Attachments.Models;

[StoreTable("attachments")]
[StoreForeignKey(nameof(SessionId), typeof(AgentSessionRecord), OnDelete = StoreDelete.Cascade)]
[StoreIndex(nameof(SessionId))]
[StoreIndex(nameof(BlobKey))]
internal sealed class AttachmentRecord
{
    [StoreKey]
    public Guid Id { get; set; }

    public Guid? SessionId { get; set; }

    public string BlobKey { get; set; } = "";

    public string Name { get; set; } = "";

    public string MediaType { get; set; } = "";

    public long SizeBytes { get; set; }

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }

    public DateTimeOffset? CommittedAt { get; set => field = value?.ToUniversalTime(); }
}
