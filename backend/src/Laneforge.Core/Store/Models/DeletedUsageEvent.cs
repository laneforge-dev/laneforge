using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[StoreTable("deleted_usage_events")]
[StoreForeignKey(nameof(SessionId), typeof(DeletedSessionCost), OnDelete = StoreDelete.Cascade)]
[StoreIndex(nameof(CreatedAt))]
internal sealed record DeletedUsageEvent
{
    public DeletedUsageEvent()
    {
    }

    public DeletedUsageEvent(Guid id, Guid sessionId, string payload, DateTimeOffset createdAt)
    {
        Id = id;
        SessionId = sessionId;
        Payload = payload;
        CreatedAt = createdAt;
    }

    [StoreKey]
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public string Payload { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }
}
