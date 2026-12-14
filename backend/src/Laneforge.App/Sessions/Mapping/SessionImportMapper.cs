using Laneforge.App.Sessions.Observed;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Mapping;

internal static class SessionImportMapper
{
    public static SessionImportSkipReasonContract ToContract(SessionImportSkipReason reason) => reason switch
    {
        SessionImportSkipReason.NotRegistered => SessionImportSkipReasonContract.NotRegistered,
        SessionImportSkipReason.Deleted => SessionImportSkipReasonContract.Deleted,
        SessionImportSkipReason.TooOld => SessionImportSkipReasonContract.TooOld,
        _ => SessionImportSkipReasonContract.NotFound
    };
}
