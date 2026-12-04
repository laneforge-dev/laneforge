namespace Laneforge.Core.Store.Models;

internal sealed record AgentEventRecord
{
    public AgentEventRecord()
    {
    }

    public AgentEventRecord(long id, Guid sessionId, long sequence, string kind, string payload, DateTimeOffset createdAt)
    {
        Id = id;
        SessionId = sessionId;
        Sequence = sequence;
        Kind = kind;
        Payload = payload;
        CreatedAt = createdAt;
    }

    public long Id { get; set; }

    public Guid SessionId { get; set; }

    public long Sequence { get; set; }

    public string Kind { get; set; } = "";

    public string Payload { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }
}
