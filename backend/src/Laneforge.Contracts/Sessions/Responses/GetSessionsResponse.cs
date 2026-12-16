using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.Contracts.Sessions.Responses;

public sealed record GetSessionsResponse(IReadOnlyList<AgentSessionContract> Sessions, string? Next);
