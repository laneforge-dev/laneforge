using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Observed;

internal readonly record struct ObservedLaneMatch(Guid? RepositoryId, Guid? LaneId, string? RepositoryPath, SessionImportFolderStateContract State)
{
    public static ObservedLaneMatch None { get; } = new(null, null, null, SessionImportFolderStateContract.Missing);
}
