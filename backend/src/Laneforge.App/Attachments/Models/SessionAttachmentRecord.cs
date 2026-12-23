using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Attachments.Models;

[StoreTable("session_attachments")]
internal sealed class SessionAttachmentRecord
{
    [StoreKey(Order = 0)]
    [StoreForeignKey(typeof(AgentSessionRecord), OnDelete = StoreDelete.Cascade)]
    public Guid SessionId { get; set; }

    [StoreKey(Order = 1)]
    [StoreForeignKey(typeof(AttachmentRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex]
    public Guid AttachmentId { get; set; }
}
