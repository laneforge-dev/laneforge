namespace Laneforge.App.Sessions.Models;

[StoreTable("agent_events")]
internal sealed class AgentEventRecord
{
    public long Id { get; set; }

    [StoreForeignKey(typeof(AgentSessionRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex(With = [nameof(Sequence)], IsUnique = true)]
    public Guid SessionId { get; set; }

    public long Sequence { get; set; }

    [StoreIndex(With = [nameof(CreatedAt)])]
    public string Kind { get; set; } = "";

    public string Payload { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }
}
