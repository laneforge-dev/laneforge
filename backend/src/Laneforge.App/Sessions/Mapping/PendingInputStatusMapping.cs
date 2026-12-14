using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Mapping;

internal static class PendingInputStatusMapping
{
    public static PendingInputStatusContract From(PendingInputStatus status) => status switch
    {
        PendingInputStatus.Open => PendingInputStatusContract.Open,
        PendingInputStatus.Answered => PendingInputStatusContract.Answered,
        PendingInputStatus.AnsweredElsewhere => PendingInputStatusContract.AnsweredElsewhere,
        PendingInputStatus.Cancelled => PendingInputStatusContract.Cancelled,
        PendingInputStatus.Dismissed => PendingInputStatusContract.Dismissed,
        PendingInputStatus.Expired => PendingInputStatusContract.Expired,
        _ => PendingInputStatusContract.SessionEnded
    };

    public static PendingInputStatus ToAgent(PendingInputStatusContract status) => status switch
    {
        PendingInputStatusContract.Open => PendingInputStatus.Open,
        PendingInputStatusContract.Answered => PendingInputStatus.Answered,
        PendingInputStatusContract.AnsweredElsewhere => PendingInputStatus.AnsweredElsewhere,
        PendingInputStatusContract.Cancelled => PendingInputStatus.Cancelled,
        PendingInputStatusContract.Dismissed => PendingInputStatus.Dismissed,
        PendingInputStatusContract.Expired => PendingInputStatus.Expired,
        _ => PendingInputStatus.SessionEnded
    };
}
