namespace Laneforge.Contracts.Sessions.Models;

[EnumText]
public enum PendingInputStatusContract
{
    [Text("open")] Open,
    [Text("answered")] Answered,
    [Text("answered-elsewhere")] AnsweredElsewhere,
    [Text("cancelled")] Cancelled,
    [Text("dismissed")] Dismissed,
    [Text("expired")] Expired,
    [Text("session-ended")] SessionEnded
}
