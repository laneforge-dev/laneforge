using Laneforge.Contracts.Features.SessionImports.Models;
using Laneforge.Host.Features.Agents.Models;

namespace Laneforge.Host.Features.SessionImports.Extensions;

internal static class SessionImportContractExtensions
{
    extension(SessionFolderState state)
    {
        internal SessionImportFolderStateContract ToContract() => state switch
        {
            SessionFolderState.Registered => SessionImportFolderStateContract.Registered,
            SessionFolderState.GitRepository => SessionImportFolderStateContract.GitRepository,
            SessionFolderState.NotGit => SessionImportFolderStateContract.NotGit,
            _ => SessionImportFolderStateContract.Missing
        };
    }

    extension(SessionImportSkipReason reason)
    {
        internal SessionImportSkipReasonContract ToContract() => reason switch
        {
            SessionImportSkipReason.NotRegistered => SessionImportSkipReasonContract.NotRegistered,
            SessionImportSkipReason.Deleted => SessionImportSkipReasonContract.Deleted,
            _ => SessionImportSkipReasonContract.NotFound
        };
    }
}
