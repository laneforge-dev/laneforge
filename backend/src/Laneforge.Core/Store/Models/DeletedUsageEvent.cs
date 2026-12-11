namespace Laneforge.Core.Store.Models;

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

    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public string Payload { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }
}
