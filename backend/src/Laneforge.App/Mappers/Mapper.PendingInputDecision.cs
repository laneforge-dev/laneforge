using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static PendingInputDecisionContract Map(PendingInputDecision decision) => decision switch
    {
        PendingInputDecision.Allow => PendingInputDecisionContract.Allow,
        PendingInputDecision.AllowForSession => PendingInputDecisionContract.AllowForSession,
        _ => PendingInputDecisionContract.Deny
    };

    public static PendingInputDecision Map(PendingInputDecisionContract decision) => decision switch
    {
        PendingInputDecisionContract.Allow => PendingInputDecision.Allow,
        PendingInputDecisionContract.AllowForSession => PendingInputDecision.AllowForSession,
        _ => PendingInputDecision.Deny
    };
}
