namespace Laneforge.App.Sessions.Models;

[StoreTable("observed_cursors")]
internal sealed class ObservedCursorRecord
{
    [StoreKey]
    public string Path { get; set; } = "";

    [StoreForeignKey(typeof(AgentSessionRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex]
    public Guid SessionId { get; set; }

    public string Cursor { get; set; } = "";

    public DateTimeOffset LastWriteTime { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
