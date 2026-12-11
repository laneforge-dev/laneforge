using Laneforge.Contracts.Features.SessionImports.Models;

namespace Laneforge.Contracts.Features.SessionImports.Endpoints.ScanSessions;

public sealed record ScanSessionsResponse(IReadOnlyList<SessionImportFolderContract> Folders);
