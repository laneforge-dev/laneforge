using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Live.Models;

[StoreTable("live_messages")]
internal sealed class LiveMessageRecord
{
    public Guid Id { get; set; }

    [StoreForeignKey(typeof(AgentSessionRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex(With = [nameof(State)])]
    public Guid SessionId { get; set; }

    public string Text { get; set; } = "";

    public string AttachmentIds { get; set; } = "";

    [StoreIndex]
    public LiveMessageState State { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
