namespace Laneforge.App.Sessions.Models;

[StoreTable("agent_events")]
[StoreForeignKey(nameof(SessionId), typeof(AgentSessionRecord), OnDelete = StoreDelete.Cascade)]
[StoreIndex(nameof(SessionId), nameof(Sequence), IsUnique = true)]
[StoreIndex(nameof(Kind), nameof(CreatedAt))]
internal sealed class AgentEventRecord
{
    [StoreKey(AutoIncrement = true)]
    public long Id { get; set; }

    public Guid SessionId { get; set; }

    public long Sequence { get; set; }

    public string Kind { get; set; } = "";

    public string Payload { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }
}
