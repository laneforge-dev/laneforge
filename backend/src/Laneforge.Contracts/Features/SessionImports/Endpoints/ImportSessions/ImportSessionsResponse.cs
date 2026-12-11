using Laneforge.Contracts.Features.Agents.Models;
using Laneforge.Contracts.Features.SessionImports.Models;

namespace Laneforge.Contracts.Features.SessionImports.Endpoints.ImportSessions;

public sealed record ImportSessionsResponse(
    IReadOnlyList<AgentSessionContract> Imported,
    IReadOnlyList<SessionImportSkipContract> Skipped);
