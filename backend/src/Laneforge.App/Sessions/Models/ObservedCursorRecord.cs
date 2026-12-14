namespace Laneforge.App.Sessions.Models;

[StoreTable("observed_cursors")]
[StoreForeignKey(nameof(SessionId), typeof(AgentSessionRecord), OnDelete = StoreDelete.Cascade)]
[StoreIndex(nameof(SessionId))]
internal sealed class ObservedCursorRecord
{
    [StoreKey]
    public string Path { get; set; } = "";

    public Guid SessionId { get; set; }

    public string Cursor { get; set; } = "";

    public DateTimeOffset LastWriteTime { get; set => field = value.ToUniversalTime(); }

    public DateTimeOffset UpdatedAt { get; set => field = value.ToUniversalTime(); }
}
