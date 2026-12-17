namespace Laneforge.Agents.Models.PendingInputs;

[EnumText]
public enum PendingInputStatus
{
    [Text("open")] Open,
    [Text("answered")] Answered,
    [Text("answered-elsewhere")] AnsweredElsewhere,
    [Text("cancelled")] Cancelled,
    [Text("dismissed")] Dismissed,
    [Text("expired")] Expired,
    [Text("session-ended")] SessionEnded
}
