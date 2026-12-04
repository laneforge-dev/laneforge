namespace Laneforge.Core.PendingInputs.Models;

internal enum PendingInputStatus
{
    Open,
    Answered,
    AnsweredElsewhere,
    Cancelled,
    Dismissed,
    Expired,
    SessionEnded
}
