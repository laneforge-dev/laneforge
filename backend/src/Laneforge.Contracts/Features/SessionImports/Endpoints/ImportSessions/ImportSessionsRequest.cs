using Laneforge.Contracts.Features.SessionImports.Models;

namespace Laneforge.Contracts.Features.SessionImports.Endpoints.ImportSessions;

public sealed record ImportSessionsRequest(IReadOnlyList<SessionImportKeyContract>? Sessions);
