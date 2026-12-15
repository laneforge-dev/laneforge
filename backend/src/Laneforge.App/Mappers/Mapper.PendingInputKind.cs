using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static PendingInputKindContract Map(PendingInputKind kind) => kind switch
    {
        PendingInputKind.Approval => PendingInputKindContract.Approval,
        PendingInputKind.Question => PendingInputKindContract.Question,
        PendingInputKind.Plan => PendingInputKindContract.Plan,
        _ => PendingInputKindContract.Elicitation
    };
}
