using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.Contracts.Sessions.Responses;

public sealed record ScanSessionsResponse(IReadOnlyList<SessionImportFolderContract> Folders);
