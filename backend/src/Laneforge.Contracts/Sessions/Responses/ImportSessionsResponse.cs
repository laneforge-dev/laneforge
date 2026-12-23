using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.Contracts.Sessions.Responses;

public sealed record ImportSessionsResponse(IReadOnlyList<AgentSessionContract> Imported, IReadOnlyList<SessionImportSkipContract> Skipped);
