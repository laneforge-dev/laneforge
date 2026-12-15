using Laneforge.App.Sessions.Observed;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static SessionImportSkipReasonContract Map(SessionImportSkipReason reason) => reason switch
    {
        SessionImportSkipReason.NotRegistered => SessionImportSkipReasonContract.NotRegistered,
        SessionImportSkipReason.Deleted => SessionImportSkipReasonContract.Deleted,
        SessionImportSkipReason.TooOld => SessionImportSkipReasonContract.TooOld,
        _ => SessionImportSkipReasonContract.NotFound
    };
}
