using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Live.Models;

[StoreTable("live_messages")]
[StoreForeignKey(nameof(SessionId), typeof(AgentSessionRecord), OnDelete = StoreDelete.Cascade)]
[StoreIndex(nameof(SessionId), nameof(State))]
[StoreIndex(nameof(State))]
internal sealed class LiveMessageRecord
{
    [StoreKey]
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public string Text { get; set; } = "";

    public string AttachmentIds { get; set; } = "";

    public LiveMessageState State { get; set; }

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }

    public DateTimeOffset UpdatedAt { get; set => field = value.ToUniversalTime(); }
}
